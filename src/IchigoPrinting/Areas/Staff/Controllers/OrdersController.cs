using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.Areas.Staff.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace IchigoPrinting.Areas.Staff.Controllers;

[Area("Staff")]
[Authorize(Roles = "Staff,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OrdersController(StaffOrderQueries orders, DesignRevisions designs, OrderProgressService progress,
    Notifications notifications, OrderShippingChanges shipping, ShippingPricing pricing, CarrierShipments shipments,
    IchigoPrinting.Data.AppDbContext db, PreOrderBatchService batches, TimeProvider clock,
    VnPayPaymentService vnPayPayments) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? status, int page = 1, bool need = false, CancellationToken ct = default)
    {
        OrderStatus? selected = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest();
            selected = parsed;
        }
        return View(await orders.GetPageAsync(selected, page, ct, need));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        // F25: staff see the result VNPay holds, even if the IPN and the customer's return never reached this machine.
        if (vnPayPayments.IsEnabled && await vnPayPayments.ReconcileOrderAsync(id, ct))
            await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
        var details = await orders.GetDetailsAsync(id, ct);
        if (details is null) return NotFound();
        var options = await progress.GetAvailableNextStatusesAsync(id, ct);
        return View(details with
        {
            ProgressOptions = options.Select(status => new StaffOrderProgressOption(status, StaffOrderQueries.StatusLabel(status))).ToArray(),
            Order = await db.Orders.AsNoTracking().SingleAsync(item => item.Id == id, ct),
            CarrierConfigured = shipments.IsConfigured,
            DesignsApproved = await DesignsApprovedAsync(id, ct),
            Batch = await db.PreOrderBatchItems.AsNoTracking().Where(item => item.OrderId == id && item.RemovedAt == null)
                .Join(db.PreOrderBatches, item => item.PreOrderBatchId, batch => batch.Id,
                    (item, batch) => new StaffBatchLink(batch.Id, batch.BatchCode, batch.Name, batch.Status, batch.ConcurrencyToken))
                .FirstOrDefaultAsync(ct),
            OpenBatches = await OpenBatchesAsync(ct),
            Payments = await (from payment in db.Payments.AsNoTracking()
                              join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                              where quote.OrderId == id
                              orderby payment.CreatedAt descending
                              select new StaffPaymentRow(payment.PaymentCode, payment.Provider, payment.ProviderTransactionId,
                                  quote.VersionNumber, payment.Amount, payment.ReceivedAmount, payment.Status,
                                  payment.ReconciliationStatus, payment.CreatedAt, payment.PaidAt, payment.VerifiedAt,
                                  payment.ReconciliationNote ?? payment.FailureReason)).ToListAsync(ct)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProgress(int id, OrderStatus? newStatus, string? note,
        string? trackingNumber, DateTime? estimatedDeliveryAt, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0 || newStatus is null || note?.Length > 1000 || trackingNumber?.Length > 200)
            return BadRequest();
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Challenge();

        var result = await progress.UpdateStatusAsync(actorId, id, newStatus.Value, note, trackingNumber, estimatedDeliveryAt, ct);
        switch (result)
        {
            case OrderProgressResult.Success:
                await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
                TempData["OrderNotice"] = "Tiến độ đơn hàng đã được cập nhật.";
                return RedirectToAction(nameof(Details), new { id });
            case OrderProgressResult.NotFound: return NotFound();
            case OrderProgressResult.Conflict: return Conflict("Đơn hàng vừa được cập nhật. Hãy tải lại trang.");
            case OrderProgressResult.NotEligible:
                TempData["OrderError"] = "Đơn hàng chưa đáp ứng điều kiện để bắt đầu sản xuất.";
                break;
            default:
                TempData["OrderError"] = "Trạng thái mới không phải bước tiếp theo hợp lệ.";
                break;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, int designFileId, bool? approve,
        string? rejectionReason, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0 || designFileId <= 0 || approve is null ||
            rejectionReason?.Length > 2000) return BadRequest();

        var reviewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(reviewerId)) return Challenge();

        try
        {
            var result = await designs.ReviewFileAsync(reviewerId, id, designFileId,
                approve.Value, rejectionReason, ct);
            switch (result)
            {
                case DesignReviewOutcome.Success:
                    // Only a rejection changes the order status (to Cần chỉnh sửa) and needs the customer to act.
                    if (!approve.Value) await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
                    TempData["OrderNotice"] = approve.Value
                        ? "Thiết kế đã được duyệt."
                        : "Thiết kế đã bị từ chối và đơn hàng cần chỉnh sửa.";
                    break;
                case DesignReviewOutcome.NotAuthorized: return Forbid();
                case DesignReviewOutcome.NotFound: return NotFound();
                case DesignReviewOutcome.Conflict:
                    return Conflict("Đơn hàng vừa được cập nhật. Hãy tải lại trang trước khi kiểm duyệt tiếp.");
                case DesignReviewOutcome.NotRequired:
                    TempData["OrderError"] = "Mặt thiết kế này không bắt buộc theo cấu hình sản phẩm.";
                    break;
                case DesignReviewOutcome.NotLatestRevision:
                    TempData["OrderError"] = "Không thể kiểm duyệt revision cũ. Hãy tải lại trang.";
                    break;
                default:
                    TempData["OrderError"] = "File không còn ở trạng thái chờ duyệt hoặc đơn hàng không còn đủ điều kiện.";
                    break;
            }
        }
        catch (DesignValidationException ex)
        {
            TempData["OrderError"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // BR08 for staff: before the quote is accepted the fee is priced again; after payment the accepted fee stays.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDelivery(int id, [Bind(Prefix = "Shipping")] ShippingChangeInput input, CancellationToken ct)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Challenge();
        if (!ModelState.IsValid)
        {
            TempData["OrderError"] = ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message)) ?? "Thông tin giao hàng chưa hợp lệ.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await shipping.UpdateAsync(actorId, null, id, input, ct);
        if (result.Status == ShippingChangeStatus.NotFound) return NotFound();
        if (result.Status == ShippingChangeStatus.Updated)
        {
            await notifications.DeliveryChangedAsync(id, notifications.BaseUrl(Request), ct);
            TempData["OrderNotice"] = result.FeeLocked
                ? "Đã cập nhật thông tin giao hàng. Phí đã chốt trong báo giá giữ nguyên; khách đã được báo qua email."
                : result.QuoteSuperseded
                    ? "Đã cập nhật thông tin giao hàng và tính lại phí. Báo giá đang mở không còn hiệu lực, hãy gửi báo giá mới."
                    : "Đã cập nhật thông tin giao hàng và tính lại phí.";
        }
        else TempData["OrderError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EstimateDelivery(int id, int provinceId, int wardId, string? address,
        DeliveryMethod method, CancellationToken ct)
    {
        if (!Enum.IsDefined(method)) return BadRequest();
        var price = await shipping.EstimateAsync(null, id, method, provinceId, wardId, address ?? "", ct);
        if (price is null) return NotFound();
        return Json(ShippingEstimateJson.From(price, await pricing.PickupAvailableAsync(wardId, ct)));
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("pickup")]
    public async Task<IActionResult> ConfirmPickup(int id, string? pickupCode, CancellationToken ct)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Challenge();
        switch (await progress.ConfirmPickupAsync(actorId, id, pickupCode, ct))
        {
            case OrderProgressResult.Success:
                await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
                TempData["OrderNotice"] = "Đã giao hàng cho khách tại cửa hàng; đơn hoàn thành.";
                break;
            case OrderProgressResult.NotFound: return NotFound();
            case OrderProgressResult.NotEligible:
                TempData["OrderError"] = "Mã nhận hàng không đúng.";
                break;
            default:
                TempData["OrderError"] = "Đơn không ở trạng thái sẵn sàng nhận tại cửa hàng.";
                break;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateShipment(int id, CancellationToken ct)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Challenge();
        var result = await shipments.CreateAsync(actorId, id, ct);
        if (result.Ok) await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
        TempData[result.Ok ? "OrderNotice" : "OrderError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncShipment(int id, CancellationToken ct)
    {
        var result = await shipments.SyncAsync(id, ct);
        if (result.Completed) await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
        else if (result.Issue is { } issue) await notifications.CarrierIssueAsync(id, issue, notifications.BaseUrl(Request), ct);
        TempData[result.Issue is null ? "OrderNotice" : "OrderError"] = result.Completed ? "Giao Hàng Nhanh xác nhận đã giao; đơn hoàn thành."
            : result.Issue is { } problem ? $"Giao Hàng Nhanh báo: {problem}. Khách đã được báo qua email; hãy liên hệ khách hoặc GHN để xử lý."
            : "Đã cập nhật trạng thái từ Giao Hàng Nhanh.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // F27 from the order page: put a paid order into an open batch without leaving the order.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToBatch(int id, int batchId, string? token, CancellationToken ct)
    {
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Challenge();
        if (batchId <= 0 || string.IsNullOrWhiteSpace(token)) return BadRequest();
        var result = await batches.AddAsync(batchId, token, [id], actorId, ct);
        if (result.Success) await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
        TempData[result.Success ? "OrderNotice" : "OrderError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<bool> DesignsApprovedAsync(int orderId, CancellationToken ct)
    {
        var revisions = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => db.OrderItems.Any(item => item.Id == revision.OrderItemId && item.OrderId == orderId))
            .Select(revision => new { revision.OrderItemId, revision.RevisionNumber, revision.ReviewStatus })
            .ToListAsync(ct);
        var latest = revisions.GroupBy(revision => revision.OrderItemId)
            .Select(group => group.OrderByDescending(revision => revision.RevisionNumber).First()).ToList();
        return latest.Count > 0 && latest.All(revision => revision.ReviewStatus == DesignReviewStatus.Approved);
    }

    private async Task<IReadOnlyList<StaffBatchLink>> OpenBatchesAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return await db.PreOrderBatches.AsNoTracking()
            .Where(batch => batch.Status == BatchStatus.Open && batch.OpenAt <= now && batch.CloseAt > now)
            .OrderBy(batch => batch.CloseAt)
            .Select(batch => new StaffBatchLink(batch.Id, batch.BatchCode, batch.Name, batch.Status, batch.ConcurrencyToken))
            .ToListAsync(ct);
    }
}

using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer")]
public sealed class OrdersController(CustomerOrders orders, QuoteVouchers vouchers, DesignRevisions designs,
    MoMoPaymentService momoPayments, OrderShippingChanges shipping, ShippingPricing shippingPricing,
    VnPayPaymentService vnPayPayments, Notifications notifications) : Controller
{
    private const long MaximumRequestBytes = 128L * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> Index(OrderStatus? status, int page = 1, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (status.HasValue && !Enum.IsDefined(status.Value)) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        return View(await orders.ListAsync(userId, status, page, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var model = await orders.DetailsAsync(userId, id, ct);
        if (model is null) return NotFound();
        // Settle any VNPay attempt that has no verified result yet (see VnPayPaymentService.ReconcileOrderAsync).
        if (vnPayPayments.IsEnabled && model.Payments.Any(payment => payment.Provider == "VNPay" && payment.VerifiedAt == null))
        {
            if (await vnPayPayments.ReconcileOrderAsync(id, ct))
                await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct);
            model = await orders.DetailsAsync(userId, id, ct) ?? model;
        }
        ViewData["VnPayEnabled"] = vnPayPayments.IsEnabled;
        return View(model);
    }

    // BR08: the customer changes delivery details before accepting a quote; the fee is priced again.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateShipping(int id, [Bind(Prefix = "Shipping")] ShippingChangeInput input, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (!ModelState.IsValid)
        {
            TempData["OrderError"] = ModelState.Values.SelectMany(value => value.Errors).Select(error => error.ErrorMessage)
                .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message)) ?? "Thông tin giao hàng chưa hợp lệ.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var result = await shipping.UpdateAsync(userId, userId, id, input, ct);
        if (result.Status == ShippingChangeStatus.NotFound) return NotFound();
        if (result.Status == ShippingChangeStatus.Updated)
            TempData["OrderNotice"] = result.QuoteSuperseded
                ? "Đã cập nhật thông tin giao hàng. Báo giá cũ không còn hiệu lực, nhân viên sẽ gửi báo giá mới với phí giao hàng mới."
                : "Đã cập nhật thông tin giao hàng và phí giao hàng dự kiến.";
        else TempData["OrderError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EstimateShipping(int id, int provinceId, int wardId, string? address,
        DeliveryMethod method, CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (!Enum.IsDefined(method)) return BadRequest();
        var price = await shipping.EstimateAsync(userId, id, method, provinceId, wardId, address ?? "", ct);
        if (price is null) return NotFound();
        return Json(ShippingEstimateJson.From(price, await shippingPricing.PickupAvailableAsync(wardId, ct)));
    }

    // GD5-04: the customer sends a new design revision after staff asked for changes (BR04).
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumRequestBytes, ValueCountLimit = 2048)]
    public async Task<IActionResult> ReuploadDesign(int id, List<DesignReuploadItem> items, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        try
        {
            var outcome = await designs.ReuploadAsync(userId, id, items, ct);
            switch (outcome)
            {
                case DesignReuploadOutcome.Success:
                    TempData["OrderNotice"] = "Đã gửi phiên bản thiết kế mới. Nhân viên sẽ kiểm tra lại.";
                    break;
                case DesignReuploadOutcome.NotFound: return NotFound();
                case DesignReuploadOutcome.Conflict: return Conflict("Đơn hàng vừa được cập nhật. Hãy tải lại trang.");
                default:
                    TempData["OrderError"] = "Đơn hàng không ở trạng thái cần chỉnh sửa thiết kế.";
                    break;
            }
        }
        catch (DesignValidationException ex)
        {
            TempData["OrderError"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptQuote(int quoteId, CancellationToken ct)
    {
        if (!ModelState.IsValid || quoteId <= 0) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var result = await orders.AcceptQuoteAsync(userId, quoteId, ct);
        switch (result)
        {
            case QuoteActionResult.Success:
                TempData["OrderNotice"] = "Đã xác nhận báo giá. Bạn có thể tiếp tục thanh toán.";
                break;
            case QuoteActionResult.NotFound: return NotFound();
            case QuoteActionResult.Conflict: return Conflict("Đơn hàng vừa được cập nhật. Hãy tải lại trang.");
            case QuoteActionResult.VoucherInvalid:
                TempData["OrderError"] = "Mã giảm giá trên báo giá không còn hợp lệ (hết hạn, hết lượt hoặc đã thay đổi). Hãy gỡ hoặc áp dụng lại mã.";
                break;
            default:
                TempData["OrderError"] = "Báo giá không còn hiệu lực hoặc đơn hàng chưa đủ điều kiện xác nhận.";
                break;
        }
        return RedirectToAction(nameof(Details), new { id = await orders.FindOrderIdForQuoteAsync(userId, quoteId, ct) });
    }

    // GD5-17: the customer applies or removes a voucher on a sent quote; the server recalculates the total.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyVoucher(int quoteId, string? voucherCode, CancellationToken ct)
    {
        if (!ModelState.IsValid || quoteId <= 0) return BadRequest();
        if (string.IsNullOrWhiteSpace(voucherCode))
        {
            TempData["OrderError"] = "Hãy nhập mã giảm giá.";
        }
        else
        {
            var redirect = await ChangeVoucherAsync(quoteId, voucherCode, ct);
            if (redirect is not null) return redirect;
        }
        return await BackToOrderAsync(quoteId, ct);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveVoucher(int quoteId, CancellationToken ct)
    {
        if (!ModelState.IsValid || quoteId <= 0) return BadRequest();
        var redirect = await ChangeVoucherAsync(quoteId, null, ct);
        return redirect ?? await BackToOrderAsync(quoteId, ct);
    }

    private async Task<IActionResult?> ChangeVoucherAsync(int quoteId, string? voucherCode, CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var result = await vouchers.ApplyForCustomerAsync(userId, quoteId, voucherCode, ct);
        if (result.Status == QuoteVoucherStatus.QuoteNotFound) return NotFound();
        if (result.Pricing is { } pricing)
        {
            var vi = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
            TempData["OrderNotice"] = pricing.VoucherCode is null
                ? "Đã gỡ mã giảm giá. Tổng báo giá được tính lại."
                : $"Đã áp dụng mã {pricing.VoucherCode}. Bạn được giảm {pricing.DiscountAmount.ToString("N0", vi)} ₫, tổng mới {pricing.TotalAmount.ToString("N0", vi)} ₫.";
        }
        else
        {
            TempData["OrderError"] = QuoteVouchers.Describe(result.Status);
        }
        return null;
    }

    private async Task<IActionResult> BackToOrderAsync(int quoteId, CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var orderId = await orders.FindOrderIdForQuoteAsync(userId, quoteId, ct);
        return orderId.HasValue ? RedirectToAction(nameof(Details), new { id = orderId.Value }) : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> Pay(int quoteId, CancellationToken ct)
    {
        if (quoteId <= 0) return NotFound();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var model = await orders.PaymentPageAsync(userId, quoteId, ct);
        if (model is null) return NotFound();
        if (vnPayPayments.IsEnabled && model.Payments.Any(payment => payment.Provider == "VNPay" && payment.VerifiedAt == null))
        {
            if (await vnPayPayments.ReconcileOrderAsync(model.Order.Id, ct))
            {
                await notifications.OrderStatusChangedAsync(model.Order.Id, notifications.BaseUrl(Request), ct);
                TempData["OrderNotice"] = "VNPay xác nhận giao dịch đã thanh toán thành công.";
                return RedirectToAction(nameof(Details), new { id = model.Order.Id });
            }
            model = await orders.PaymentPageAsync(userId, quoteId, ct) ?? model;
        }
        ViewData["VnPayEnabled"] = vnPayPayments.IsEnabled;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> StartVnPay(int quoteId, CancellationToken ct)
    {
        if (!vnPayPayments.IsEnabled) return NotFound();
        if (quoteId <= 0) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();

        var result = await vnPayPayments.StartAsync(userId, quoteId,
            HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1", $"{Request.Scheme}://{Request.Host}", ct);
        if (result.Started && Uri.TryCreate(result.Url, UriKind.Absolute, out var payUri) &&
            payUri.Scheme == Uri.UriSchemeHttps && IchigoPrinting.Infrastructure.VnPayOptions.IsSandboxHost(payUri.Host))
            return Redirect(result.Url!);

        TempData["OrderError"] = result.Error ?? "Không tạo được giao dịch VNPay Sandbox. Hãy thử lại sau.";
        var orderId = await orders.FindOrderIdForQuoteAsync(userId, quoteId, ct);
        return orderId.HasValue ? RedirectToAction(nameof(Pay), new { quoteId }) : NotFound();
    }

    [HttpGet]
    public async Task<IActionResult> MoMoReturn(int quoteId, [FromQuery] MoMoNotification result, CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var orderId = await orders.FindOrderIdForQuoteAsync(userId, quoteId, ct);
        if (!orderId.HasValue) return NotFound();
        // MoMo signs the redirect with the same fields as the IPN. On a machine MoMo cannot reach (localhost), the IPN
        // never arrives, so a correctly signed redirect is applied the same way; the IPN later finds it already done.
        if (!string.IsNullOrEmpty(result.Signature) && momoPayments.VerifyNotification(result) &&
            await momoPayments.ApplyNotificationAsync(result, ct))
            TempData["OrderNotice"] = result.ResultCode == 0
                ? "Thanh toán MoMo thành công. Đơn hàng đã được ghi nhận thanh toán."
                : "Giao dịch MoMo chưa thành công: " + result.Message;
        else
            TempData["OrderNotice"] = "MoMo đã chuyển bạn về Ichigo Printing. Trạng thái thanh toán sẽ cập nhật khi MoMo xác nhận.";
        return RedirectToAction(nameof(Details), new { id = orderId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> VnPayReturn(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var result = await vnPayPayments.ReturnResultAsync(userId, Request.Query, ct);
        if (result is null) return BadRequest("Kết quả trả về từ VNPay không hợp lệ.");
        // The redirect carries the same signed fields as the IPN. If the IPN has not arrived (it cannot reach a
        // machine whose public address changed), apply the verified result here. ApplyNotificationAsync checks the
        // signature, merchant and amount again and is idempotent, so a later IPN or a reload changes nothing twice.
        if (await vnPayPayments.ApplyNotificationAsync(Request.Query, ct) == VnPayApplyResult.Applied)
        {
            if (await vnPayPayments.PaidOrderIdAsync(Request.Query, ct) is { } paidOrderId)
                await notifications.OrderStatusChangedAsync(paidOrderId, notifications.BaseUrl(Request), ct);
            result = await vnPayPayments.ReturnResultAsync(userId, Request.Query, ct) ?? result;
        }
        TempData[result.Succeeded ? "OrderNotice" : "OrderError"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.OrderId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0 || reason?.Length > 500) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var result = await orders.CancelAsync(userId, id, reason, ct);
        switch (result)
        {
            case CancelOrderResult.Success:
                TempData["OrderNotice"] = "Đơn hàng đã được hủy.";
                break;
            case CancelOrderResult.NotFound: return NotFound();
            case CancelOrderResult.Conflict: return Conflict("Đơn hàng vừa được cập nhật. Hãy tải lại trang.");
            case CancelOrderResult.PaymentNeedsResolution:
                TempData["OrderError"] = "Đơn còn giao dịch đang chờ hoặc cần đối soát nên chưa thể hủy an toàn.";
                break;
            default:
                TempData["OrderError"] = "Đơn hàng không đủ điều kiện hủy.";
                break;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

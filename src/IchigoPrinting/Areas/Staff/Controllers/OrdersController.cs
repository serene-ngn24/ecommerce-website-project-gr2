using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.Areas.Staff.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IchigoPrinting.Areas.Staff.Controllers;

[Area("Staff")]
[Authorize(Roles = "Staff,Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OrdersController(StaffOrderQueries orders, DesignRevisions designs, OrderProgressService progress) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? status, int page = 1, CancellationToken ct = default)
    {
        OrderStatus? selected = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest();
            selected = parsed;
        }
        return View(await orders.GetPageAsync(selected, page, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var details = await orders.GetDetailsAsync(id, ct);
        if (details is null) return NotFound();
        var options = await progress.GetAvailableNextStatusesAsync(id, ct);
        return View(details with
        {
            ProgressOptions = options.Select(status => new StaffOrderProgressOption(status, StaffOrderQueries.StatusLabel(status))).ToArray()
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
}

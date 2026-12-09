using System.Security.Claims;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class CheckoutController(OrderService orders) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        var preview = await orders.GetPreviewAsync(userId, cancellationToken);
        if (preview.Cart.Items.Count == 0)
        {
            TempData["CartError"] = "Giỏ hàng đang trống. Hãy chọn sản phẩm trước khi checkout.";
            return RedirectToAction("Index", "Cart");
        }
        return View(new CheckoutPage(new CheckoutInput
        {
            CheckoutToken = preview.CheckoutToken,
            ShippingRegionCode = preview.Regions.FirstOrDefault()?.Code ?? ""
        }, preview));
    }

    [HttpPost]
    public async Task<IActionResult> Index([FromForm] CheckoutInput form, CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        if (ModelState.IsValid)
        {
            var result = await orders.CreateAsync(userId, form, cancellationToken);
            if (result.Status is CheckoutStatus.Created or CheckoutStatus.Existing)
                return RedirectToAction(nameof(Confirmation), new { id = result.OrderId });
            ModelState.AddModelError(string.Empty, result.Message ?? (result.Status switch
            {
                CheckoutStatus.EmptyCart => "Giỏ hàng đang trống.",
                CheckoutStatus.InvalidRegion => "Khu vực giao hàng không hợp lệ hoặc đã ngừng áp dụng.",
                CheckoutStatus.MissingDesign => "Yêu cầu in chưa đủ điều kiện gửi. Hãy kiểm tra file thiết kế và quy cách.",
                CheckoutStatus.CartChanged => "Giỏ hàng, giá hoặc phí giao hàng đã thay đổi. Hãy xem lại.",
                CheckoutStatus.CodeExhausted => "Hệ thống đã đạt giới hạn mã đơn trong ngày. Vui lòng liên hệ hỗ trợ.",
                CheckoutStatus.Conflict => "Yêu cầu này đang được xử lý hoặc thông tin đã thay đổi.",
                _ => "Thông tin checkout không hợp lệ."
            }));
        }
        var preview = await orders.GetPreviewAsync(userId, cancellationToken);
        form.CheckoutToken = preview.CheckoutToken;
        ModelState.Remove(nameof(form.CheckoutToken));
        return View(new CheckoutPage(form, preview));
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(int id, CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        var receipt = await orders.GetReceiptAsync(userId, id, cancellationToken);
        return receipt is null ? NotFound() : View(receipt);
    }

    [HttpPost]
    public async Task<IActionResult> EstimateShipping([FromForm] string? province,
        [FromForm] string? ward, [FromForm] string? address, CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        var result = await orders.EstimateShippingAsync(province ?? "", ward ?? "", address ?? "", cancellationToken);
        return Json(new { status = result.Status, code = result.Region?.Code,
            name = result.Region?.Name, locality = result.Locality, fee = result.Region?.FeeAmount });
    }

    private string? CustomerId() => User.Identity?.IsAuthenticated == true && User.IsInRole("Customer")
        ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private IActionResult AccessDenied() => User.Identity?.IsAuthenticated == true
        ? StatusCode(StatusCodes.Status403Forbidden)
        : Unauthorized("Đăng nhập với tài khoản khách hàng để checkout.");
}

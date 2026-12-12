using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer"), AutoValidateAntiforgeryToken]
public sealed class CheckoutController(OrderService orders, QuoteVouchers vouchers, GhnShipping carrier,
    CartService cart, IWebHostEnvironment environment, UserManager<ApplicationUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var preview = await orders.GetPreviewAsync(user.Id, ct);
        if (preview.Cart.Items.Count == 0) return RedirectToAction("Index", "Cart", new { area = "" });
        return View(new CheckoutPage(new CheckoutInput
        {
            CheckoutToken = preview.CheckoutToken,
            RecipientName = user.FullName ?? "",
            PhoneNumber = user.PhoneNumber ?? "",
            Email = user.Email ?? "",
            ShippingRegionCode = preview.Regions.FirstOrDefault()?.Code ?? ""
        }, preview));
    }

    [HttpPost]
    public async Task<IActionResult> Submit([FromForm] CheckoutInput form, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (ModelState.IsValid && !string.IsNullOrWhiteSpace(form.RequestedVoucherCode))
        {
            // Tell the customer now if the code cannot work, instead of at the quote step.
            var cart = await orders.GetPreviewAsync(userId, ct);
            var check = await vouchers.PreviewForCheckoutAsync(userId, form.RequestedVoucherCode, (long)decimal.Truncate(cart.Cart.Subtotal), ct);
            if (check.Status != QuoteVoucherStatus.Ready)
                ModelState.AddModelError(nameof(form.RequestedVoucherCode),
                    QuoteVouchers.Describe(check.Status) + " Bạn có thể xóa mã để tiếp tục gửi yêu cầu.");
        }
        if (ModelState.IsValid)
        {
            var result = await orders.CreateAsync(userId, form, ct);
            if (result.Status is CheckoutStatus.Created or CheckoutStatus.Existing)
                return RedirectToAction(nameof(Success), new { id = result.OrderId });
            ModelState.AddModelError(string.Empty, result.Message ?? result.Status switch
            {
                CheckoutStatus.EmptyCart => "Giỏ hàng đang trống.",
                CheckoutStatus.InvalidRegion => "Chưa xác định được vùng hoặc phí giao hàng.",
                CheckoutStatus.MissingDesign => "Thiếu file thiết kế hợp lệ.",
                CheckoutStatus.CartChanged => "Giỏ, giá, file hoặc phí đã thay đổi. Hãy xem lại.",
                _ => "Yêu cầu không hợp lệ hoặc đang được xử lý."
            });
        }
        var preview = await orders.GetPreviewAsync(userId, ct);
        form.CheckoutToken = preview.CheckoutToken;
        ModelState.Remove(nameof(form.CheckoutToken));
        return View("Index", new CheckoutPage(form, preview));
    }

    [HttpGet]
    public async Task<IActionResult> Success(int id, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var receipt = await orders.GetReceiptAsync(userId, id, ct);
        return receipt is null ? NotFound() : View(receipt);
    }

    [HttpGet]
    public async Task<IActionResult> VoucherPreview(string? code, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (string.IsNullOrWhiteSpace(code)) return Json(new { ok = false, message = "Nhập mã ưu đãi để kiểm tra." });
        var cart = await orders.GetPreviewAsync(userId, ct);
        var result = await vouchers.PreviewForCheckoutAsync(userId, code, (long)decimal.Truncate(cart.Cart.Subtotal), ct);
        return Json(result.Pricing is { } pricing
            ? new { ok = true, message = "Mã hợp lệ với giỏ hiện tại. Mức giảm chính thức được tính lại theo báo giá.",
                code = pricing.VoucherCode, discount = pricing.DiscountAmount }
            : (object)new { ok = false, message = QuoteVouchers.Describe(result.Status) });
    }

    // GHN address lists for the checkout form. Results are cached on the server for 12 hours.
    [HttpGet]
    public async Task<IActionResult> CarrierProvinces(CancellationToken ct)
    {
        if (!carrier.IsConfigured) return NotFound();
        var provinces = await carrier.ProvincesAsync(ct);
        return provinces is null ? StatusCode(503, new { error = GhnShipping.Describe("error") }) : Json(provinces);
    }

    [HttpGet]
    public async Task<IActionResult> CarrierWards(int provinceId, CancellationToken ct)
    {
        if (!carrier.IsConfigured) return NotFound();
        var wards = await carrier.WardsAsync(provinceId, ct);
        return wards is null ? StatusCode(503, new { error = GhnShipping.Describe("error") }) : Json(wards);
    }

    [HttpPost]
    public async Task<IActionResult> EstimateCarrierShipping([FromForm] int provinceId, [FromForm] int wardId,
        [FromForm] string? address, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (!carrier.IsConfigured) return NotFound();
        var quantity = (await cart.GetPageAsync(userId, false, ct)).TotalQuantity;
        var quote = await carrier.QuoteAsync(provinceId, wardId, address ?? "", quantity, ct);
        return Json(new { status = quote.Status, fee = quote.Fee, message = quote.Fee is null ? GhnShipping.Describe(quote.Status) : null,
            locality = quote.Ward is null || quote.Province is null ? null : $"{quote.Ward.Name}, {quote.Province.Name}",
            // Only on a developer machine: shows GHN's own error text to help set up the account.
            detail = environment.IsDevelopment() ? carrier.LastError : null });
    }

    [HttpPost]
    public async Task<IActionResult> EstimateShipping([FromForm] string? province,
        [FromForm] string? ward, [FromForm] string? address, CancellationToken ct)
    {
        var result = await orders.EstimateShippingAsync(province ?? "", ward ?? "", address ?? "", ct);
        return Json(new { status = result.Status, code = result.Region?.Code,
            name = result.Region?.Name, locality = result.Locality, fee = result.Region?.FeeAmount });
    }
}

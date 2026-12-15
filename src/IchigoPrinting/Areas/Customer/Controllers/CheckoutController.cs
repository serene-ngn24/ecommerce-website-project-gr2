using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer"), AutoValidateAntiforgeryToken]
public sealed class CheckoutController(OrderService orders, QuoteVouchers vouchers, GhnShipping carrier,
    ShippingPricing shippingPricing, CartService cart, IWebHostEnvironment environment, UserManager<ApplicationUser> users, Notifications notifications) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var preview = await orders.GetPreviewAsync(user.Id, ct);
        if (preview.Cart.Items.Count == 0) return RedirectToAction("Index", "Cart", new { area = "" });
        // Start from the address of the customer's latest GHN-priced order, so a returning customer does not type it again.
        var last = await orders.LastDeliveryAsync(user.Id, ct);
        return View(new CheckoutPage(new CheckoutInput
        {
            CheckoutToken = preview.CheckoutToken,
            RecipientName = last?.RecipientName ?? user.FullName ?? "",
            PhoneNumber = last?.PhoneNumber ?? user.PhoneNumber ?? "",
            Email = user.Email ?? "",
            CarrierProvinceId = last?.CarrierProvinceId,
            CarrierWardId = last?.CarrierWardId,
            AddressLine = last?.DeliveryMethod == DeliveryMethod.HomeDelivery ? last.AddressLine : null
        }, preview) { Vouchers = await vouchers.PublicForCheckoutAsync(user.Id, (long)decimal.Truncate(preview.Cart.Subtotal), ct) });
    }

    [HttpPost]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("order-write")]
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
            {
                // F36: confirmation email once per order; a repeated submit (Existing) does not send it again.
                if (result.Status == CheckoutStatus.Created && result.OrderId is int createdId)
                    await notifications.OrderPlacedAsync(createdId, notifications.BaseUrl(Request), ct);
                return RedirectToAction(nameof(Success), new { id = result.OrderId });
            }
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
        return View("Index", new CheckoutPage(form, preview)
        {
            Vouchers = await vouchers.PublicForCheckoutAsync(userId, (long)decimal.Truncate(preview.Cart.Subtotal), ct)
        });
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
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("voucher")]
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

    [HttpPost]
    public async Task<IActionResult> EstimateCarrierShipping([FromForm] int provinceId, [FromForm] int wardId,
        [FromForm] string? address, [FromForm] DeliveryMethod method, CancellationToken ct)
    {
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        if (!Enum.IsDefined(method)) return BadRequest();
        var page = await cart.GetPageAsync(userId, false, ct);
        var goods = (long)decimal.Truncate(page.Subtotal);
        var price = await shippingPricing.PriceAsync(method, provinceId, wardId, address ?? "", page.TotalQuantity, goods, ct);
        if (!price.Ok)
        {
            // The pickup choice can still be offered when the home delivery fee is the part that failed.
            return Json(new { ok = false, error = price.Error, pickupAvailable = await shippingPricing.PickupAvailableAsync(wardId, ct),
                detail = environment.IsDevelopment() ? carrier.LastError : null });
        }
        var missing = price.Method == DeliveryMethod.HomeDelivery && price.Payable > 0
            ? await shippingPricing.MissingForFreeShippingAsync(goods, price.InnerCity, ct) : null;
        var settings = await shippingPricing.SettingsAsync(ct);
        return Json(new
        {
            ok = true, method = price.Method.ToString(), originalFee = price.OriginalFee, support = price.Support, payable = price.Payable,
            estimate = price.IsEstimate, pickupAvailable = price.PickupAvailable, program = price.ProgramName,
            missingForFree = missing, locality = $"{price.WardName}, {price.ProvinceName}",
            pickupAddress = price.PickupAvailable ? settings.PickupAddress : null,
            pickupHours = price.PickupAvailable ? settings.PickupHours : null
        });
    }
}

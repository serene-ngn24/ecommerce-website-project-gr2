using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer"), AutoValidateAntiforgeryToken]
public sealed class CheckoutController(OrderService orders, UserManager<ApplicationUser> users) : Controller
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

    [HttpPost]
    public async Task<IActionResult> EstimateShipping([FromForm] string? province,
        [FromForm] string? ward, [FromForm] string? address, CancellationToken ct)
    {
        var result = await orders.EstimateShippingAsync(province ?? "", ward ?? "", address ?? "", ct);
        return Json(new { status = result.Status, code = result.Region?.Code,
            name = result.Region?.Name, locality = result.Locality, fee = result.Region?.FeeAmount });
    }
}

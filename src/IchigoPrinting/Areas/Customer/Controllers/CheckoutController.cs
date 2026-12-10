using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer")]
public sealed class CheckoutController(
    CustomerCheckout checkout,
    AppDbContext db,
    UserManager<ApplicationUser> users) : Controller
{
    private const long MaximumRequestBytes = 128L * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!await db.CartItems.AnyAsync(item => item.UserId == user.Id, ct))
            return RedirectToAction("Index", "Cart", new { area = "" });
        return View(new CheckoutRequestViewModel
        {
            ContactName = user.FullName ?? "",
            ContactPhone = user.PhoneNumber ?? "",
            ContactEmail = user.Email ?? "",
            RecipientName = user.FullName ?? "",
            RecipientPhone = user.PhoneNumber ?? ""
        });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaximumRequestBytes, ValueCountLimit = 2048)]
    public async Task<IActionResult> Submit(CheckoutRequestViewModel form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Index", form);
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        try
        {
            var orderId = await checkout.SubmitAsync(userId, form, ct);
            return RedirectToAction(nameof(Success), new { id = orderId });
        }
        catch (CheckoutValidationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View("Index", form);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Success(int id, CancellationToken ct)
    {
        if (id <= 0) return NotFound();
        var userId = users.GetUserId(User);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var order = await db.Orders.AsNoTracking().Where(item => item.Id == id && item.UserId == userId)
            .Select(item => new CheckoutSuccessViewModel(item.Id, item.OrderCode, item.CreatedAt))
            .SingleOrDefaultAsync(ct);
        return order is null ? NotFound() : View(order);
    }
}

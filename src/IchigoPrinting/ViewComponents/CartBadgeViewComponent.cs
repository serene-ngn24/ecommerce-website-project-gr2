using System.Security.Claims;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.ViewComponents;

public sealed class CartBadgeViewComponent(CartService cart) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var principal = HttpContext.User;
        var userId = principal.Identity?.IsAuthenticated == true && principal.IsInRole("Customer")
            ? principal.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        var quantity = userId is null ? 0L : await cart.GetBadgeQuantityAsync(userId, HttpContext.RequestAborted);
        return View(quantity);
    }
}

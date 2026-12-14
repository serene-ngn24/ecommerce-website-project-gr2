using System.Security.Claims;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.ViewComponents;

public sealed class OrderNotificationBellViewComponent(OrderNotifications notifications, IAuthorizationService authorization)
    : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var user = HttpContext.User;
        if (!(await authorization.AuthorizeAsync(user, OrderNotificationSetup.CustomerPolicy)).Succeeded)
            return Content(string.Empty);

        var unreadCount = await notifications.CountUnreadAsync(
            user.FindFirstValue(ClaimTypes.NameIdentifier)!, HttpContext.RequestAborted);
        return View(unreadCount);
    }
}

using System.Security.Claims;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize(Policy = OrderNotificationSetup.CustomerPolicy)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class OrderNotificationsController(OrderNotifications notifications) : Controller
{
    // The authorization policy requires a nonblank name identifier claim.
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] int pageNumber = 1, CancellationToken ct = default)
    {
        if (!ModelState.IsValid || pageNumber < 1 || pageNumber > OrderNotifications.MaximumPageNumber)
            return BadRequest();
        return View(await notifications.ListAsync(UserId, pageNumber, ct));
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount(CancellationToken ct) =>
        Json(new { unreadCount = await notifications.CountUnreadAsync(UserId, ct) });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromForm] int historyId, [FromForm] int pageNumber = 1,
        CancellationToken ct = default)
    {
        if (!ModelState.IsValid || historyId <= 0 || pageNumber < 1 || pageNumber > OrderNotifications.MaximumPageNumber)
            return BadRequest();
        if (!await notifications.MarkReadAsync(UserId, historyId, ct)) return NotFound();
        return RedirectToAction(nameof(Index), new { pageNumber });
    }
}

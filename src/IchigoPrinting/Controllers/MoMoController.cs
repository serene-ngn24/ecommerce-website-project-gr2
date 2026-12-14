using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AllowAnonymous, IgnoreAntiforgeryToken]
[Route("payments/momo")]
public sealed class MoMoController(MoMoPaymentService payments) : Controller
{
    [HttpPost("ipn")]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Ipn([FromBody] MoMoNotification? notification, CancellationToken ct)
    {
        if (notification is null || !payments.VerifyNotification(notification)) return BadRequest();
        return await payments.ApplyNotificationAsync(notification, ct) ? NoContent() : BadRequest();
    }
}

using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AllowAnonymous, IgnoreAntiforgeryToken, Route("api/webhooks/sepay")]
public sealed class SePayController(SePayPaymentService payments, Notifications notifications, ILogger<SePayController> log) : Controller
{
    [HttpPost, RequestSizeLimit(65536)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        if (Request.Headers["X-SePay-Timestamp"].Count != 1 || Request.Headers["X-SePay-Signature"].Count != 1)
            return Unauthorized(new { success = false });
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, ct);
        if (buffer.Length > 65536) return BadRequest(new { success = false });
        var result = await payments.ReceiveAsync(buffer.ToArray(), Request.Headers["X-SePay-Timestamp"].ToString(),
            Request.Headers["X-SePay-Signature"].ToString(), ct);
        if (result.PaidOrderId is int id)
        {
            try { await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(Request), ct); }
            catch (Exception ex) { log.LogWarning(ex, "SePay payment committed but notification failed for order {Id}.", id); }
        }
        return StatusCode(result.HttpStatus, new { success = result.Success });
    }
}

using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AllowAnonymous, IgnoreAntiforgeryToken, Route("payments/vnpay")]
public sealed class VnPayController(VnPayPaymentService payments) : Controller
{
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn(CancellationToken ct)
    {
        var result = await payments.ApplyNotificationAsync(Request.Query, ct);
        var (code, message) = result switch
        {
            VnPayApplyResult.Applied => ("00", "Confirm Success"),
            VnPayApplyResult.AlreadyApplied => ("02", "Order Already Update"),
            VnPayApplyResult.NotFound => ("01", "Order not Found"),
            VnPayApplyResult.InvalidAmount => ("04", "Invalid Amount"),
            VnPayApplyResult.InvalidChecksum or VnPayApplyResult.InvalidMerchant => ("97", "Invalid Checksum"),
            _ => ("99", "Unknown error")
        };
        return Json(new { RspCode = code, Message = message });
    }
}

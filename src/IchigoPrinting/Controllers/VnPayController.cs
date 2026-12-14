using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AllowAnonymous, IgnoreAntiforgeryToken, Route("payments/vnpay")]
public sealed class VnPayController(VnPayPaymentService payments, Notifications notifications) : Controller
{
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn(CancellationToken ct)
    {
        var result = await payments.ApplyNotificationAsync(Request.Query, ct);
        // BR10: the customer gets the Paid email once, when this IPN moved the order to Paid.
        if (result == VnPayApplyResult.Applied && await payments.PaidOrderIdAsync(Request.Query, ct) is { } orderId)
            await notifications.OrderStatusChangedAsync(orderId, notifications.BaseUrl(Request), ct);
        var (code, message) = result switch
        {
            VnPayApplyResult.Applied => ("00", "Confirm Success"),
            VnPayApplyResult.AlreadyApplied => ("02", "Order Already Update"),
            VnPayApplyResult.NotFound => ("01", "Order not Found"),
            VnPayApplyResult.InvalidAmount => ("04", "Invalid Amount"),
            VnPayApplyResult.InvalidChecksum or VnPayApplyResult.InvalidMerchant => ("97", "Invalid Checksum"),
            _ => ("99", "Unknown error")
        };
        // VNPay reads the exact names RspCode and Message; the default camelCase would send rspCode.
        return new JsonResult(new { RspCode = code, Message = message }, new System.Text.Json.JsonSerializerOptions());
    }
}

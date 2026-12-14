using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IchigoPrinting.Services;

public sealed class MoMoPaymentService(
    HttpClient http,
    AppDbContext db,
    QuoteVouchers vouchers,
    TimeProvider clock,
    IOptions<MoMoOptions> options)
{
    private readonly MoMoOptions _options = options.Value;
    private static readonly TimeSpan PaymentLifetime = TimeSpan.FromMinutes(15);

    public bool IsEnabled => _options.Enabled;

    public async Task<MoMoStartResult> StartAsync(string userId, int quoteId, string publicBaseUrl,
        CancellationToken ct)
    {
        if (!IsEnabled || !HasCredentials() || !Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
            return new(false, null, "MoMo sandbox chưa được cấu hình đầy đủ. Cần khóa Test và URL callback HTTPS công khai.");

        var now = clock.GetUtcNow().UtcDateTime;
        Payment payment;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == quoteId, ct);
            if (quote is null) return new(false, null, "Không tìm thấy báo giá.");
            var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId && item.UserId == userId, ct);
            if (order is null) return new(false, null, "Không tìm thấy đơn hàng.");
            if (quote.Status != QuoteStatus.Accepted || order.Status != OrderStatus.AwaitingPayment ||
                quote.TotalAmount is < 1000 or > 50_000_000 ||
                (quote.ExpiresAt.HasValue && quote.ExpiresAt.Value <= now))
                return new(false, null, "Báo giá chưa đủ điều kiện thanh toán MoMo hoặc số tiền nằm ngoài giới hạn sandbox.");

            var expiredPending = await db.Payments.Where(item => item.QuoteId == quoteId &&
                item.Status == PaymentStatus.Pending && item.ExpiresAt <= now).ToListAsync(ct);
            foreach (var expired in expiredPending) expired.Status = PaymentStatus.Expired;

            if (await db.Payments.AnyAsync(item => item.QuoteId == quoteId &&
                    (item.Status == PaymentStatus.Pending || item.Status == PaymentStatus.Succeeded ||
                     item.Status == PaymentStatus.ReceivedUnapplied), ct))
                return new(false, null, "Báo giá đã có giao dịch đang chờ hoặc đã được xử lý.");

            if (await vouchers.RecheckUsageAsync(quote, userId, ct) != QuoteVoucherStatus.Ready)
                return new(false, null, "Voucher trên báo giá không còn đủ điều kiện sử dụng.");

            var requestId = Guid.NewGuid().ToString("N");
            payment = new Payment
            {
                QuoteId = quote.Id,
                PaymentCode = "MOMO-" + Guid.NewGuid().ToString("N"),
                Provider = "MoMo",
                IdempotencyKey = requestId,
                Amount = quote.TotalAmount,
                Currency = "VND",
                Status = PaymentStatus.Pending,
                ReconciliationStatus = ReconciliationStatus.None,
                CreatedAt = now,
                ExpiresAt = now.Add(PaymentLifetime)
            };
            db.Payments.Add(payment);
            try
            {
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateException)
            {
                return new(false, null, "Không thể tạo giao dịch mới cho báo giá này. Hãy tải lại đơn hàng.");
            }
        }

        var redirect = new UriBuilder(new Uri(baseUri, "/Customer/Orders/MoMoReturn"))
        {
            Query = "quoteId=" + quoteId.ToString(CultureInfo.InvariantCulture)
        };
        var redirectUrl = redirect.Uri.ToString();
        var ipnUrl = new Uri(baseUri, "/payments/momo/ipn").ToString();
        var orderInfo = $"Thanh toan Ichigo {payment.PaymentCode}";
        var request = new MoMoCreateRequest
        {
            PartnerCode = _options.PartnerCode,
            AccessKey = _options.AccessKey,
            RequestId = payment.IdempotencyKey,
            Amount = payment.Amount,
            OrderId = payment.PaymentCode,
            OrderInfo = orderInfo,
            RedirectUrl = redirectUrl,
            IpnUrl = ipnUrl,
            RequestType = "captureWallet",
            ExtraData = "",
            Lang = "vi"
        };
        request.Signature = Sign(RequestSignatureData(request), _options.SecretKey);

        try
        {
            var endpoint = new Uri(new Uri(_options.BaseUrl.TrimEnd('/') + "/"), "v2/gateway/api/create");
            using var response = await http.PostAsJsonAsync(endpoint, request, ct);
            if (!response.IsSuccessStatusCode)
                return await FailStartAsync(payment.Id, $"MoMo phản hồi HTTP {(int)response.StatusCode}.", ct);

            var result = await response.Content.ReadFromJsonAsync<MoMoCreateResponse>(cancellationToken: ct);
            if (result is null || result.ResultCode != 0 || string.IsNullOrWhiteSpace(result.PayUrl) ||
                result.RequestId != payment.IdempotencyKey || result.OrderId != payment.PaymentCode ||
                result.Amount != payment.Amount || !VerifyCreateResponse(result) ||
                !Uri.TryCreate(result.PayUrl, UriKind.Absolute, out var payUri) || payUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(payUri.Host, new Uri(_options.BaseUrl).Host, StringComparison.OrdinalIgnoreCase))
                return await FailStartAsync(payment.Id, result?.Message ?? "Phản hồi tạo giao dịch MoMo không hợp lệ.", ct);

            return new(true, result.PayUrl, null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or UriFormatException)
        {
            return await FailStartAsync(payment.Id, "Không kết nối được MoMo sandbox. Giao dịch chưa được xác nhận.", ct);
        }
    }

    public bool VerifyNotification(MoMoNotification notification) =>
        IsEnabled && HasCredentials() && notification.OrderType == "momo_wallet" &&
        string.Equals(notification.PartnerCode, _options.PartnerCode, StringComparison.Ordinal) &&
        FixedTimeEquals(Sign(NotificationSignatureData(notification), _options.SecretKey), notification.Signature);

    public async Task<bool> ApplyNotificationAsync(MoMoNotification notification, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var payment = await db.Payments.SingleOrDefaultAsync(item => item.Provider == "MoMo" &&
            item.PaymentCode == notification.OrderId, ct);
        if (payment is null || payment.IdempotencyKey != notification.RequestId) return false;

        if (payment.Status == PaymentStatus.Succeeded) return true;
        if (payment.Status == PaymentStatus.ReceivedUnapplied) return true;

        var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == payment.QuoteId, ct);
        if (quote is null) return false;
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId, ct);
        if (order is null) return false;

        var now = clock.GetUtcNow().UtcDateTime;
        var successful = notification.ResultCode == 0;
        if (!successful)
        {
            payment.Status = PaymentStatus.Failed;
            payment.VerifiedAt = now;
            payment.ProviderTransactionId = notification.TransId > 0 ? notification.TransId.ToString(CultureInfo.InvariantCulture) : null;
            payment.FailureReason = Limit(notification.Message, 500);
        }
        else
        {
            payment.ProviderTransactionId = notification.TransId > 0
                ? notification.TransId.ToString(CultureInfo.InvariantCulture) : null;
            payment.ReceivedAmount = notification.Amount;
            payment.ReceivedCurrency = "VND";
            payment.VerifiedAt = now;
            payment.PaidAt = now;

            var anotherPaymentNeedsResolution = await db.Payments.AnyAsync(item => item.QuoteId == quote.Id &&
                item.Id != payment.Id && (item.Status == PaymentStatus.Pending ||
                    item.Status == PaymentStatus.Succeeded || item.Status == PaymentStatus.ReceivedUnapplied), ct);
            if (order.Status == OrderStatus.AwaitingPayment && quote.Status == QuoteStatus.Accepted &&
                payment.Amount == notification.Amount && notification.TransId > 0 && !anotherPaymentNeedsResolution)
            {
                payment.Status = PaymentStatus.Succeeded;
                order.Status = OrderStatus.Paid;
                order.UpdatedAt = now;
                order.ConcurrencyToken = Guid.NewGuid().ToString("N");
                db.OrderStatusHistory.Add(new OrderStatusHistory
                {
                    OrderId = order.Id,
                    PreviousStatus = OrderStatus.AwaitingPayment,
                    NewStatus = OrderStatus.Paid,
                    ChangedAt = now,
                    Note = "MoMo IPN đã xác minh thanh toán thành công."
                });
            }
            else
            {
                payment.Status = PaymentStatus.ReceivedUnapplied;
                payment.ReconciliationStatus = ReconciliationStatus.Required;
                payment.ReconciliationNote = "MoMo báo đã nhận tiền nhưng đơn/báo giá không còn đủ điều kiện tự động áp dụng.";
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException)
        {
            // An IPN may be retried; do not mark an already-applied transaction as paid twice.
            db.ChangeTracker.Clear();
            return await db.Payments.AnyAsync(item => item.Provider == "MoMo" &&
                item.ProviderTransactionId == notification.TransId.ToString(CultureInfo.InvariantCulture) &&
                (item.Status == PaymentStatus.Succeeded || item.Status == PaymentStatus.ReceivedUnapplied), ct);
        }
    }

    private async Task<MoMoStartResult> FailStartAsync(int paymentId, string message, CancellationToken ct)
    {
        var payment = await db.Payments.SingleOrDefaultAsync(item => item.Id == paymentId, ct);
        if (payment is { Status: PaymentStatus.Pending })
        {
            payment.Status = PaymentStatus.Failed;
            payment.VerifiedAt = clock.GetUtcNow().UtcDateTime;
            payment.FailureReason = Limit(message, 500);
            await db.SaveChangesAsync(ct);
        }
        return new(false, null, message);
    }

    private bool HasCredentials() => !string.IsNullOrWhiteSpace(_options.PartnerCode) &&
        !string.IsNullOrWhiteSpace(_options.AccessKey) && !string.IsNullOrWhiteSpace(_options.SecretKey);

    private bool VerifyCreateResponse(MoMoCreateResponse response)
    {
        if (string.IsNullOrWhiteSpace(response.Signature) || response.Amount <= 0) return false;
        var data = $"accessKey={_options.AccessKey}&amount={response.Amount}&message={response.Message}" +
                   $"&orderId={response.OrderId}&partnerCode={response.PartnerCode}&payUrl={response.PayUrl}" +
                   $"&requestId={response.RequestId}&responseTime={response.ResponseTime}&resultCode={response.ResultCode}";
        return response.PartnerCode == _options.PartnerCode && FixedTimeEquals(Sign(data, _options.SecretKey), response.Signature);
    }

    private static string RequestSignatureData(MoMoCreateRequest request) =>
        $"accessKey={request.AccessKey}&amount={request.Amount}&extraData={request.ExtraData}&ipnUrl={request.IpnUrl}" +
        $"&orderId={request.OrderId}&orderInfo={request.OrderInfo}&partnerCode={request.PartnerCode}" +
        $"&redirectUrl={request.RedirectUrl}&requestId={request.RequestId}&requestType={request.RequestType}";

    private string NotificationSignatureData(MoMoNotification notification) =>
        $"accessKey={_options.AccessKey}&amount={notification.Amount}&extraData={notification.ExtraData}" +
        $"&message={notification.Message}&orderId={notification.OrderId}&orderInfo={notification.OrderInfo}" +
        $"&orderType={notification.OrderType}&partnerCode={notification.PartnerCode}&payType={notification.PayType}" +
        $"&requestId={notification.RequestId}&responseTime={notification.ResponseTime}" +
        $"&resultCode={notification.ResultCode}&transId={notification.TransId}";

    private static string Sign(string data, string key) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.UTF8.GetBytes(data)));

    private static bool FixedTimeEquals(string expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(actual)) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(expected), Convert.FromHexString(actual));
        }
        catch (FormatException) { return false; }
    }

    private static string Limit(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? "MoMo không xác nhận giao dịch." : value[..Math.Min(value.Length, maxLength)];
}

public sealed record MoMoStartResult(bool Started, string? PayUrl, string? Error);

public sealed class MoMoCreateRequest
{
    public string PartnerCode { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string RequestId { get; set; } = "";
    public long Amount { get; set; }
    public string OrderId { get; set; } = "";
    public string OrderInfo { get; set; } = "";
    public string RedirectUrl { get; set; } = "";
    public string IpnUrl { get; set; } = "";
    public string RequestType { get; set; } = "captureWallet";
    public string ExtraData { get; set; } = "";
    public string Lang { get; set; } = "vi";
    public string Signature { get; set; } = "";
}

public sealed class MoMoCreateResponse
{
    public string PartnerCode { get; set; } = "";
    public string RequestId { get; set; } = "";
    public string OrderId { get; set; } = "";
    public long Amount { get; set; }
    public long ResponseTime { get; set; }
    public string Message { get; set; } = "";
    public int ResultCode { get; set; }
    public string PayUrl { get; set; } = "";
    public string Signature { get; set; } = "";
}

public sealed class MoMoNotification
{
    public string PartnerCode { get; set; } = "";
    public string OrderId { get; set; } = "";
    public string RequestId { get; set; } = "";
    public long Amount { get; set; }
    public string OrderInfo { get; set; } = "";
    public string OrderType { get; set; } = "";
    public long TransId { get; set; }
    public string Message { get; set; } = "";
    public string ExtraData { get; set; } = "";
    public string PayType { get; set; } = "";
    public long ResponseTime { get; set; }
    public int ResultCode { get; set; }
    public string Signature { get; set; } = "";
}

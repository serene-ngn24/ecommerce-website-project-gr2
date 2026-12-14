using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IchigoPrinting.Services;

public enum VnPayApplyResult { Applied, AlreadyApplied, InvalidChecksum, InvalidMerchant, NotFound, InvalidAmount, Conflict }

public sealed class VnPayPaymentService(AppDbContext db, QuoteVouchers vouchers, TimeProvider clock,
    IOptions<VnPayOptions> options)
{
    private readonly VnPayOptions _options = options.Value;
    private static readonly TimeSpan PaymentLifetime = TimeSpan.FromMinutes(15);

    public bool IsEnabled => IsConfigured;

    public async Task<(bool Started, string? Url, string? Error)> StartAsync(string userId, int quoteId,
        string remoteIp, CancellationToken ct)
    {
        if (!IsConfigured || !Uri.TryCreate(_options.PublicBaseUrl, UriKind.Absolute, out var publicUri) ||
            publicUri.Scheme != Uri.UriSchemeHttps)
            return (false, null, "VNPay Sandbox chưa được cấu hình đủ mã Terminal, Hash Secret và URL HTTPS công khai.");

        var now = clock.GetUtcNow().UtcDateTime;
        Payment payment;
        await using (var tx = await db.Database.BeginTransactionAsync(ct))
        {
            var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == quoteId, ct);
            if (quote is null) return (false, null, "Không tìm thấy báo giá.");
            var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId && item.UserId == userId, ct);
            if (order is null) return (false, null, "Không tìm thấy đơn hàng.");
            if (quote.Status != QuoteStatus.Accepted || order.Status != OrderStatus.AwaitingPayment ||
                quote.TotalAmount is < 5000 or > 50_000_000 ||
                (quote.ExpiresAt.HasValue && quote.ExpiresAt.Value <= now))
                return (false, null, "Báo giá chưa đủ điều kiện hoặc số tiền nằm ngoài giới hạn VNPay Sandbox.");

            var expired = await db.Payments.Where(item => item.QuoteId == quoteId &&
                item.Status == PaymentStatus.Pending && item.ExpiresAt <= now).ToListAsync(ct);
            foreach (var item in expired) item.Status = PaymentStatus.Expired;
            if (expired.Count > 0) await db.SaveChangesAsync(ct);
            if (await db.Payments.AnyAsync(item => item.QuoteId == quoteId &&
                    (item.Status == PaymentStatus.Pending || item.Status == PaymentStatus.Succeeded ||
                     item.Status == PaymentStatus.ReceivedUnapplied), ct))
                return (false, null, "Báo giá đã có giao dịch đang chờ hoặc đã được xử lý.");
            if (await vouchers.RecheckUsageAsync(quote, userId, ct) != QuoteVoucherStatus.Ready)
                return (false, null, "Voucher trên báo giá không còn đủ điều kiện sử dụng.");

            var code = "VNP-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
            payment = new Payment
            {
                QuoteId = quote.Id, PaymentCode = code, Provider = "VNPay",
                IdempotencyKey = Guid.NewGuid().ToString("N"), Amount = quote.TotalAmount, Currency = "VND",
                Status = PaymentStatus.Pending, ReconciliationStatus = ReconciliationStatus.None,
                CreatedAt = now, ExpiresAt = now.Add(PaymentLifetime)
            };
            db.Payments.Add(payment);
            try
            {
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateException)
            {
                return (false, null, "Không tạo được giao dịch VNPay mới. Hãy tải lại đơn hàng.");
            }
        }

        var vnTime = clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7));
        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = _options.TmnCode.Trim(),
            ["vnp_Amount"] = checked(payment.Amount * 100).ToString(CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND",
            ["vnp_CreateDate"] = vnTime.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_ExpireDate"] = vnTime.Add(PaymentLifetime).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture),
            ["vnp_IpAddr"] = NormalizeIp(remoteIp),
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = "Thanh toan Ichigo " + payment.PaymentCode,
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = new Uri(publicUri, "/Customer/Orders/VnPayReturn").ToString(),
            ["vnp_TxnRef"] = payment.PaymentCode
        };
        var hash = Sign(parameters);
        var query = string.Join("&", parameters.Select(pair => Encode(pair.Key) + "=" + Encode(pair.Value)));
        var url = _options.PaymentUrl.TrimEnd('?') + "?" + query + "&vnp_SecureHash=" + hash;
        return (true, url, null);
    }

    public async Task<int?> FindOrderIdForReturnAsync(string userId, IQueryCollection query, CancellationToken ct)
    {
        if (!TryReadSignedParameters(query, out var parameters) ||
            !parameters.TryGetValue("vnp_TmnCode", out var merchant) || merchant != _options.TmnCode.Trim() ||
            !parameters.TryGetValue("vnp_TxnRef", out var code)) return null;
        return await (from payment in db.Payments.AsNoTracking()
                      join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                      join order in db.Orders.AsNoTracking() on quote.OrderId equals order.Id
                      where payment.Provider == "VNPay" && payment.PaymentCode == code && order.UserId == userId
                      select (int?)order.Id).SingleOrDefaultAsync(ct);
    }

    public async Task<VnPayApplyResult> ApplyNotificationAsync(IQueryCollection query, CancellationToken ct)
    {
        if (!TryReadSignedParameters(query, out var p)) return VnPayApplyResult.InvalidChecksum;
        if (!p.TryGetValue("vnp_TmnCode", out var merchant) || merchant != _options.TmnCode.Trim())
            return VnPayApplyResult.InvalidMerchant;
        if (!p.TryGetValue("vnp_TxnRef", out var code) || string.IsNullOrWhiteSpace(code))
            return VnPayApplyResult.NotFound;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var payment = await db.Payments.SingleOrDefaultAsync(item => item.Provider == "VNPay" && item.PaymentCode == code, ct);
        if (payment is null) return VnPayApplyResult.NotFound;
        if (p.TryGetValue("vnp_CurrCode", out var currency) && currency != payment.Currency)
            return VnPayApplyResult.InvalidAmount;
        if (!p.TryGetValue("vnp_Amount", out var amountText) ||
            !long.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) ||
            amount != checked(payment.Amount * 100)) return VnPayApplyResult.InvalidAmount;

        if (payment.Status == PaymentStatus.Succeeded || payment.Status == PaymentStatus.ReceivedUnapplied)
            return VnPayApplyResult.AlreadyApplied;
        if (!p.TryGetValue("vnp_ResponseCode", out var responseCode) ||
            !p.TryGetValue("vnp_TransactionStatus", out var transactionStatus)) return VnPayApplyResult.Conflict;

        var now = clock.GetUtcNow().UtcDateTime;
        var transactionNo = p.GetValueOrDefault("vnp_TransactionNo");
        payment.ProviderTransactionId = string.IsNullOrWhiteSpace(transactionNo) ? null : transactionNo;
        payment.VerifiedAt = now;
        var suspiciousPayment = responseCode == "07" || transactionStatus == "07";
        if ((responseCode != "00" || transactionStatus != "00") && !suspiciousPayment)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "VNPay response=" + responseCode + ", status=" + transactionStatus;
        }
        else
        {
            var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == payment.QuoteId, ct);
            var order = quote is null ? null : await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId, ct);
            if (quote is null || order is null) return VnPayApplyResult.NotFound;
            payment.ReceivedAmount = payment.Amount;
            payment.ReceivedCurrency = payment.Currency;
            payment.PaidAt = now;

            var anotherPaymentNeedsResolution = await db.Payments.AnyAsync(item => item.QuoteId == quote.Id &&
                item.Id != payment.Id && (item.Status == PaymentStatus.Pending || item.Status == PaymentStatus.Succeeded ||
                    item.Status == PaymentStatus.ReceivedUnapplied), ct);
            if (suspiciousPayment || string.IsNullOrWhiteSpace(transactionNo) ||
                payment.Status != PaymentStatus.Pending || order.Status != OrderStatus.AwaitingPayment ||
                quote.Status != QuoteStatus.Accepted || !long.TryParse(transactionNo, out var transId) || transId <= 0 ||
                anotherPaymentNeedsResolution)
            {
                payment.Status = PaymentStatus.ReceivedUnapplied;
                payment.ReconciliationStatus = ReconciliationStatus.Required;
                payment.ReconciliationNote = "VNPay báo đã nhận tiền nhưng giao dịch/đơn cần nhân viên đối soát trước khi áp dụng.";
            }
            else
            {
                payment.Status = PaymentStatus.Succeeded;
                order.Status = OrderStatus.Paid;
                order.UpdatedAt = now;
                order.ConcurrencyToken = Guid.NewGuid().ToString("N");
                db.OrderStatusHistory.Add(new OrderStatusHistory
                {
                    OrderId = order.Id, PreviousStatus = OrderStatus.AwaitingPayment, NewStatus = OrderStatus.Paid,
                    ChangedAt = now, Note = "VNPay IPN đã xác minh thanh toán thành công."
                });
            }
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return VnPayApplyResult.Applied;
        }
        catch (DbUpdateConcurrencyException) { return VnPayApplyResult.Conflict; }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return await db.Payments.AnyAsync(item => item.Provider == "VNPay" &&
                item.ProviderTransactionId == payment.ProviderTransactionId &&
                (item.Status == PaymentStatus.Succeeded || item.Status == PaymentStatus.ReceivedUnapplied), ct)
                ? VnPayApplyResult.AlreadyApplied : VnPayApplyResult.Conflict;
        }
    }

    private bool IsConfigured => _options.Enabled && !string.IsNullOrWhiteSpace(_options.TmnCode) &&
        !string.IsNullOrWhiteSpace(_options.HashSecret) && Uri.TryCreate(_options.PaymentUrl, UriKind.Absolute, out var paymentUri) &&
        paymentUri.Scheme == Uri.UriSchemeHttps && paymentUri.Host.Equals("sandbox.vnpaytest.vn", StringComparison.OrdinalIgnoreCase);

    private bool TryReadSignedParameters(IQueryCollection query, out SortedDictionary<string, string> parameters)
    {
        parameters = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in query)
        {
            if (!item.Key.StartsWith("vnp_", StringComparison.Ordinal)) continue;
            if (item.Value.Count != 1) return false;
            if (item.Key is "vnp_SecureHash" or "vnp_SecureHashType") continue;
            parameters[item.Key] = item.Value.ToString();
        }
        var supplied = query["vnp_SecureHash"].ToString();
        if (!IsConfigured || supplied.Length != 128) return false;
        try
        {
            return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(Sign(parameters)), Convert.FromHexString(supplied));
        }
        catch (FormatException) { return false; }
    }

    private string Sign(IEnumerable<KeyValuePair<string, string>> parameters)
    {
        var data = string.Join("&", parameters.OrderBy(item => item.Key, StringComparer.Ordinal)
            .Select(item => Encode(item.Key) + "=" + Encode(item.Value)));
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_options.HashSecret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }

    private static string Encode(string value) => WebUtility.UrlEncode(value);
    private static string NormalizeIp(string address)
    {
        if (!System.Net.IPAddress.TryParse(address, out var ip) || System.Net.IPAddress.IsLoopback(ip)) return "127.0.0.1";
        return ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4().ToString() : ip.ToString();
    }
}

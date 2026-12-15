using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IchigoPrinting.Services;

public sealed record VnPayReturnResult(int OrderId, bool Succeeded, string Message);

public enum VnPayApplyResult { Applied, AlreadyApplied, InvalidChecksum, InvalidMerchant, NotFound, InvalidAmount, Conflict }

public sealed class VnPayPaymentService(AppDbContext db, QuoteVouchers vouchers, TimeProvider clock,
    IOptions<VnPayOptions> options, HttpClient http, ILogger<VnPayPaymentService> log)
{
    private readonly VnPayOptions _options = options.Value;
    private static readonly TimeSpan PaymentLifetime = TimeSpan.FromMinutes(15);

    public bool IsEnabled => IsConfigured;

    /// <param name="requestBaseUrl">Address the customer is browsing (e.g. http://localhost:5074). VNPay sends the
    /// browser back there when no public HTTPS address is configured; the signed return then records the payment
    /// (see OrdersController.VnPayReturn), so a teammate's machine needs no tunnel and no IPN setting.</param>
    public async Task<(bool Started, string? Url, string? Error)> StartAsync(string userId, int quoteId,
        string remoteIp, string requestBaseUrl, CancellationToken ct, bool retried = false)
    {
        Uri? publicUri = null;
        if (Uri.TryCreate(_options.PublicBaseUrl, UriKind.Absolute, out var configured) && configured.Scheme == Uri.UriSchemeHttps)
            publicUri = configured;
        else if (Uri.TryCreate(requestBaseUrl, UriKind.Absolute, out var current) &&
                 (current.Scheme == Uri.UriSchemeHttps || current.Scheme == Uri.UriSchemeHttp))
            publicUri = current;
        if (!IsConfigured || publicUri is null)
            return (false, null, "VNPay Sandbox chưa được cấu hình đủ mã Terminal và Hash Secret.");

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

            // A pending attempt blocks a new one; ask VNPay first instead of making the customer wait 15 minutes.
            if (!retried && await db.Payments.AnyAsync(item => item.QuoteId == quoteId && item.Provider == "VNPay" &&
                    item.Status == PaymentStatus.Pending, ct))
            {
                await tx.RollbackAsync(ct);
                await ReconcileOrderAsync(quote.OrderId, ct);
                db.ChangeTracker.Clear();
                return await StartAsync(userId, quoteId, remoteIp, requestBaseUrl, ct, retried: true);
            }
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

            // VNPay documents vnp_TxnRef as alphanumeric; no hyphen, so the same code can be queried later (querydr).
            var code = "VNP" + Guid.NewGuid().ToString("N").ToUpperInvariant();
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

        var vnTime = VnTime(payment.CreatedAt);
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

    public async Task<int?> FindOrderIdForReturnAsync(string userId, IQueryCollection query, CancellationToken ct) =>
        (await ReturnResultAsync(userId, query, ct))?.OrderId;

    /// <summary>
    /// The signed return redirect only tells the customer what happened; the order changes only through the IPN.
    /// The message is read from the stored payment, with the redirect's response code as a hint while the IPN is pending.
    /// </summary>
    public async Task<VnPayReturnResult?> ReturnResultAsync(string userId, IQueryCollection query, CancellationToken ct)
    {
        if (!TryReadSignedParameters(query, out var parameters) ||
            !parameters.TryGetValue("vnp_TmnCode", out var merchant) || merchant != _options.TmnCode.Trim() ||
            !parameters.TryGetValue("vnp_TxnRef", out var code)) return null;
        var row = await (from payment in db.Payments.AsNoTracking()
                         join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                         join order in db.Orders.AsNoTracking() on quote.OrderId equals order.Id
                         where payment.Provider == "VNPay" && payment.PaymentCode == code && order.UserId == userId
                         select new { OrderId = order.Id, payment.Status }).SingleOrDefaultAsync(ct);
        if (row is null) return null;
        var gatewaySucceeded = parameters.GetValueOrDefault("vnp_ResponseCode") == "00" &&
            parameters.GetValueOrDefault("vnp_TransactionStatus") == "00";
        var (succeeded, message) = row.Status switch
        {
            PaymentStatus.Succeeded => (true, "Thanh toán VNPay thành công. Đơn hàng đã được ghi nhận thanh toán."),
            PaymentStatus.ReceivedUnapplied => (true, "VNPay đã nhận tiền. Nhân viên Ichigo đang đối soát giao dịch trước khi cập nhật đơn."),
            PaymentStatus.Failed or PaymentStatus.Cancelled or PaymentStatus.Expired =>
                (false, "Giao dịch VNPay chưa thành công. Đơn chưa được ghi nhận thanh toán, bạn có thể thanh toán lại."),
            _ when gatewaySucceeded => (true, "VNPay báo giao dịch thành công. Đơn sẽ chuyển sang Đã thanh toán ngay khi Ichigo nhận xác nhận từ VNPay, bạn tải lại trang sau ít phút."),
            _ => (false, "Giao dịch VNPay chưa hoàn tất hoặc đã bị hủy. Đơn chưa được ghi nhận thanh toán.")
        };
        return new VnPayReturnResult(row.OrderId, succeeded, message);
    }

    /// <summary>Order whose status this payment moved to Paid, for the status email after the IPN.</summary>
    public Task<int?> PaidOrderIdAsync(IQueryCollection query, CancellationToken ct)
    {
        var code = query["vnp_TxnRef"].ToString();
        return (from payment in db.Payments.AsNoTracking()
                join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                where payment.Provider == "VNPay" && payment.PaymentCode == code && payment.Status == PaymentStatus.Succeeded
                select (int?)quote.OrderId).SingleOrDefaultAsync(ct);
    }

    public async Task<VnPayApplyResult> ApplyNotificationAsync(IQueryCollection query, CancellationToken ct)
    {
        if (!TryReadSignedParameters(query, out var p)) return VnPayApplyResult.InvalidChecksum;
        if (!p.TryGetValue("vnp_TmnCode", out var merchant) || merchant != _options.TmnCode.Trim())
            return VnPayApplyResult.InvalidMerchant;
        if (!p.TryGetValue("vnp_TxnRef", out var code) || string.IsNullOrWhiteSpace(code))
            return VnPayApplyResult.NotFound;

        if (!p.TryGetValue("vnp_ResponseCode", out var responseCode) ||
            !p.TryGetValue("vnp_TransactionStatus", out var transactionStatus)) return VnPayApplyResult.Conflict;
        if (!p.TryGetValue("vnp_Amount", out var amountText) ||
            !long.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            return VnPayApplyResult.InvalidAmount;
        if (p.TryGetValue("vnp_CurrCode", out var currency) && currency != "VND") return VnPayApplyResult.InvalidAmount;
        return await ApplyVerifiedAsync(code, amount, responseCode, transactionStatus, p.GetValueOrDefault("vnp_TransactionNo"), ct);
    }

    /// <summary>
    /// Records a VNPay result whose authenticity is already proven: a signed IPN or return redirect, or a signed
    /// querydr answer. Idempotent: a payment already marked received is left as it is.
    /// </summary>
    private async Task<VnPayApplyResult> ApplyVerifiedAsync(string code, long amountTimes100, string responseCode,
        string transactionStatus, string? transactionNo, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var payment = await db.Payments.SingleOrDefaultAsync(item => item.Provider == "VNPay" && item.PaymentCode == code, ct);
        if (payment is null) return VnPayApplyResult.NotFound;
        if (amountTimes100 != checked(payment.Amount * 100)) return VnPayApplyResult.InvalidAmount;
        if (payment.Status == PaymentStatus.Succeeded || payment.Status == PaymentStatus.ReceivedUnapplied)
            return VnPayApplyResult.AlreadyApplied;

        var now = clock.GetUtcNow().UtcDateTime;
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
            payment.FailureReason = null;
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
                    ChangedAt = now, Note = "VNPay đã xác minh thanh toán thành công (chữ ký, mã merchant và số tiền hợp lệ)."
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

    /// <summary>
    /// Asks VNPay (querydr API, server to server) for every VNPay attempt on the order that has no verified result
    /// yet, and records what VNPay reports. This settles a payment even when neither the IPN nor the browser return
    /// reached this machine (closed tab, tunnel restarted, IPN URL pointing elsewhere). Returns true when the order
    /// moved to Paid, so the caller sends the Paid email once.
    /// </summary>
    public async Task<bool> ReconcileOrderAsync(int orderId, CancellationToken ct)
    {
        if (!IsConfigured) return false;
        var now = clock.GetUtcNow().UtcDateTime;
        var since = now.AddDays(-7);
        var open = await (from payment in db.Payments.AsNoTracking()
                          join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                          where quote.OrderId == orderId && payment.Provider == "VNPay" && payment.VerifiedAt == null &&
                                payment.CreatedAt >= since &&
                                (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Expired)
                          select new { payment.PaymentCode, payment.CreatedAt, payment.Status, payment.ExpiresAt })
            .ToListAsync(ct);
        var paid = false;
        foreach (var item in open)
        {
            _lastQueryError = null;
            var answer = await QueryAsync(item.PaymentCode, item.CreatedAt, ct);
            if (answer is null)
            {
                // Shown to staff in the payment table (F25), so a failed lookup is visible without reading server logs.
                var note = "Tra cứu VNPay chưa được: " + (_lastQueryError ?? "không rõ");
                if (note.Length > 200) note = note[..200];
                await db.Payments.Where(payment => payment.Provider == "VNPay" && payment.PaymentCode == item.PaymentCode)
                    .ExecuteUpdateAsync(set => set.SetProperty(payment => payment.FailureReason, note), ct);
                continue;
            }
            // 00 paid, 02 failed, 07 paid but flagged (staff reconciles). Other states (01 not finished, 04 reversed,
            // refunds) are left for staff instead of being guessed.
            if (answer.TransactionStatus is "00" or "02" or "07")
            {
                var applied = await ApplyVerifiedAsync(item.PaymentCode, answer.Amount, answer.TransactionStatus,
                    answer.TransactionStatus, answer.TransactionNo, ct);
                db.ChangeTracker.Clear();
                if (applied == VnPayApplyResult.Applied && answer.TransactionStatus == "00" &&
                    await db.Orders.AnyAsync(order => order.Id == orderId && order.Status == OrderStatus.Paid, ct))
                    paid = true;
            }
            else if (answer.TransactionStatus is "01" or "91" && item.ExpiresAt is { } expires && expires <= now)
            {
                // VNPay has no completed payment for an expired attempt: close it so it is not asked again.
                await db.Payments.Where(payment => payment.Provider == "VNPay" && payment.PaymentCode == item.PaymentCode &&
                        payment.VerifiedAt == null)
                    .ExecuteUpdateAsync(set => set.SetProperty(payment => payment.Status, PaymentStatus.Expired)
                        .SetProperty(payment => payment.VerifiedAt, now), ct);
            }
        }
        return paid;
    }

    private string? _lastQueryError;

    private sealed record VnPayQueryAnswer(string TransactionStatus, long Amount, string? TransactionNo);

    private async Task<VnPayQueryAnswer?> QueryAsync(string paymentCode, DateTime createdAtUtc, CancellationToken ct)
    {
        var created = VnTime(createdAtUtc).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        const string version = "2.1.0", command = "querydr";
        var tmn = _options.TmnCode.Trim();
        var plainCode = paymentCode.Replace("-", "");

        var orderInfo = "Kiem tra giao dich " + plainCode;
        const string ip = "127.0.0.1";
        try
        {
            var requestId = Guid.NewGuid().ToString("N");
            var requestDate = clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            var hash = Hmac(string.Join("|", requestId, version, command, tmn, paymentCode, created, requestDate, ip, orderInfo));
            var body = new Dictionary<string, string>
            {
                ["vnp_RequestId"] = requestId, ["vnp_Version"] = version, ["vnp_Command"] = command, ["vnp_TmnCode"] = tmn,
                ["vnp_TxnRef"] = paymentCode, ["vnp_OrderInfo"] = orderInfo, ["vnp_TransactionDate"] = created,
                ["vnp_CreateDate"] = requestDate, ["vnp_IpAddr"] = ip, ["vnp_SecureHash"] = hash
            };
            // Buffered body with Content-Length, as VNPay's samples send it.
            using var content = new StringContent(System.Text.Json.JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(_options.QueryUrl, content, ct);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType?.Contains("json") != true)
            {
                log.LogWarning("VNPay querydr for {Code}: HTTP {Status} {Type}.", paymentCode, (int)response.StatusCode,
                    response.Content.Headers.ContentType?.MediaType);
                _lastQueryError = $"HTTP {(int)response.StatusCode}";
                return null;
            }
            var r = await response.Content.ReadFromJsonAsync<Dictionary<string, string?>>(ct);
            if (r is null) { _lastQueryError = "phản hồi rỗng"; return null; }
            var reply = r;
            string V(string key) => reply.GetValueOrDefault(key) ?? "";
            var expected = Hmac(string.Join("|", V("vnp_ResponseId"), V("vnp_Command"), V("vnp_ResponseCode"), V("vnp_Message"),
                V("vnp_TmnCode"), V("vnp_TxnRef"), V("vnp_Amount"), V("vnp_BankCode"), V("vnp_PayDate"), V("vnp_TransactionNo"),
                V("vnp_TransactionType"), V("vnp_TransactionStatus"), V("vnp_OrderInfo"), V("vnp_PromotionCode"),
                V("vnp_PromotionAmount")));
            if (!string.Equals(expected, V("vnp_SecureHash"), StringComparison.OrdinalIgnoreCase) ||
                V("vnp_TmnCode") != tmn || V("vnp_TxnRef") != paymentCode)
            {
                log.LogWarning("VNPay querydr for {Code}: unsigned or mismatched answer (code {Response}, {Message}).",
                    paymentCode, V("vnp_ResponseCode"), V("vnp_Message"));
                _lastQueryError = $"mã {V("vnp_ResponseCode")} ({V("vnp_Message")})";
                return null;
            }
            // 91: VNPay has no such transaction (the customer never reached the payment page).
            if (V("vnp_ResponseCode") == "91") return new VnPayQueryAnswer("91", 0, null);
            if (V("vnp_ResponseCode") != "00" ||
                !long.TryParse(V("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
            {
                log.LogWarning("VNPay querydr for {Code}: response {Response} ({Message}).", paymentCode,
                    V("vnp_ResponseCode"), V("vnp_Message"));
                _lastQueryError = $"mã {V("vnp_ResponseCode")} ({V("vnp_Message")})";
                return null;
            }
            log.LogInformation("VNPay querydr for {Code}: transaction status {Status}.", paymentCode, V("vnp_TransactionStatus"));
            return new VnPayQueryAnswer(V("vnp_TransactionStatus"), amount, V("vnp_TransactionNo"));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
                                       or NotSupportedException)
        {
            log.LogWarning(ex, "VNPay querydr for {Code} failed.", paymentCode);
            _lastQueryError = ex.GetType().Name;
            return null;
        }
    }

    private static DateTimeOffset VnTime(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToOffset(TimeSpan.FromHours(7));

    private string Hmac(string data)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_options.HashSecret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }

    private bool IsConfigured => _options.Enabled && !string.IsNullOrWhiteSpace(_options.TmnCode) &&
        !string.IsNullOrWhiteSpace(_options.HashSecret) && Uri.TryCreate(_options.PaymentUrl, UriKind.Absolute, out var paymentUri) &&
        paymentUri.Scheme == Uri.UriSchemeHttps && VnPayOptions.IsSandboxHost(paymentUri.Host);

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

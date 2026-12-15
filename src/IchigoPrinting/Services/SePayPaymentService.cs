using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IchigoPrinting.Services;

public sealed record SePayStartResult(bool Started, string? Error = null);
public sealed record SePayWebhookResult(bool Success, int? PaidOrderId = null, int HttpStatus = 200);
public sealed record SePayTransfer(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("gateway")] string? Gateway,
    [property: JsonPropertyName("accountNumber")] string? AccountNumber,
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("transferType")] string? TransferType,
    [property: JsonPropertyName("transferAmount")] long TransferAmount,
    [property: JsonPropertyName("referenceCode")] string? ReferenceCode);

public sealed class SePayPaymentService(AppDbContext db, QuoteVouchers vouchers, TimeProvider clock,
    IOptions<SePayOptions> options, ILogger<SePayPaymentService> log)
{
    private readonly SePayOptions settings = options.Value;
    public bool IsEnabled => settings.IsConfigured;
    public bool TestMode => settings.TestMode;
    public string AccountNumber => settings.AccountNumber;
    public string AccountName => settings.AccountName;
    public string Bank => settings.Bank;
    public string Provider => settings.Provider;
    public string QrUrl(Payment payment) => "https://vietqr.app/img?acc=" + Uri.EscapeDataString(AccountNumber) +
        "&bank=" + Uri.EscapeDataString(Bank) + "&amount=" + payment.Amount.ToString(CultureInfo.InvariantCulture) +
        "&des=" + Uri.EscapeDataString(payment.PaymentCode);

    public async Task<SePayStartResult> StartAsync(string userId, int quoteId, CancellationToken ct)
    {
        if (!IsEnabled) return new(false, "SePay chưa được cấu hình.");
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var quote = await db.Quotes.SingleOrDefaultAsync(q => q.Id == quoteId, ct);
        if (quote is null) return new(false, "Không tìm thấy báo giá.");
        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == quote.OrderId && o.UserId == userId, ct);
        if (order is null || order.Status != OrderStatus.AwaitingPayment || quote.Status != QuoteStatus.Accepted ||
            quote.TotalAmount is < 1000 or > 499_000_000 || (quote.ExpiresAt.HasValue && quote.ExpiresAt <= now))
            return new(false, "Báo giá chưa đủ điều kiện thanh toán.");
        var existing = await db.Payments.Where(p => p.QuoteId == quoteId).ToListAsync(ct);
        if (existing.Any(p => p.Status is PaymentStatus.Succeeded or PaymentStatus.ReceivedUnapplied))
            return new(false, "Báo giá đã thanh toán hoặc đang đối soát.");
        var stale = existing.Where(p => p.Status == PaymentStatus.Pending && p.ExpiresAt.HasValue && p.ExpiresAt <= now).ToList();
        foreach (var p in stale) p.Status = PaymentStatus.Expired;
        if (stale.Count > 0) await db.SaveChangesAsync(ct);
        if (existing.Any(p => p.Status == PaymentStatus.Pending && p.Provider == Provider)) return new(true);
        if (existing.Any(p => p.Status == PaymentStatus.Pending)) return new(false, "Còn giao dịch cũ đang chờ đối soát.");
        if (await vouchers.RecheckUsageAsync(quote, userId, ct) != QuoteVoucherStatus.Ready)
            return new(false, "Voucher không còn hợp lệ.");
        string? code = null;
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var candidate = "ICG" + RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            if (!await db.Payments.AnyAsync(p => p.PaymentCode == candidate, ct)) { code = candidate; break; }
        }
        if (code is null) return new(false, "Không tạo được mã thanh toán duy nhất.");
        db.Payments.Add(new Payment { QuoteId = quoteId, PaymentCode = code, Provider = Provider,
            IdempotencyKey = Guid.NewGuid().ToString("N"), Amount = quote.TotalAmount, Currency = "VND",
            Status = PaymentStatus.Pending, ReconciliationStatus = ReconciliationStatus.None,
            CreatedAt = now, ExpiresAt = now.AddMinutes(15) });
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return new(true); }
        catch (DbUpdateException) { return new(false, "Giao dịch vừa được cập nhật. Hãy tải lại trang."); }
    }

    // Sign exact original bytes: UTF8(timestamp + '.') concatenated with raw HTTP body.
    public static bool VerifySignature(byte[] body, string timestamp, string signature, string secret, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(secret) || !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
            seconds < now.ToUnixTimeSeconds() - 300 || seconds > now.ToUnixTimeSeconds() + 300 ||
            !signature.StartsWith("sha256=", StringComparison.Ordinal) || signature.Length != 71) return false;
        byte[] supplied;
        try { supplied = Convert.FromHexString(signature[7..]); } catch (FormatException) { return false; }
        var prefix = Encoding.UTF8.GetBytes(timestamp + ".");
        var signed = new byte[prefix.Length + body.Length];
        prefix.CopyTo(signed, 0); body.CopyTo(signed, prefix.Length);
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
        return CryptographicOperations.FixedTimeEquals(expected, supplied);
    }

    public async Task<SePayWebhookResult> ReceiveAsync(byte[] body, string timestamp, string signature, CancellationToken ct)
    {
        if (!IsEnabled) return new(false, HttpStatus: 503);
        if (!VerifySignature(body, timestamp, signature, settings.SecretKey, clock.GetUtcNow()))
            return new(false, HttpStatus: 401);
        SePayTransfer? transfer;
        try { transfer = JsonSerializer.Deserialize<SePayTransfer>(body); }
        catch (JsonException) { return new(false, HttpStatus: 400); }
        if (transfer is null || transfer.Id <= 0 || transfer.TransferAmount <= 0) return new(false, HttpStatus: 400);
        if (transfer.TransferType != "in" || transfer.AccountNumber != AccountNumber ||
            !string.Equals(transfer.Gateway, Bank, StringComparison.OrdinalIgnoreCase) ||
            transfer.Code is null || transfer.Code.Length != 9 || !transfer.Code.StartsWith("ICG", StringComparison.Ordinal) ||
            transfer.Code.Skip(3).Any(c => c < '0' || c > '9')) return new(true);
        var code = transfer.Code;
        // Test transactions and real transactions must never use the same provider namespace or secret.
        if (TestMode && transfer.ReferenceCode?.StartsWith("SB", StringComparison.Ordinal) != true)
            return new(false, HttpStatus: 400);
        var transactionId = transfer.Id.ToString(CultureInfo.InvariantCulture);
        var now = clock.GetUtcNow().UtcDateTime;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await db.Payments.AnyAsync(p => p.Provider == Provider && p.ProviderTransactionId == transactionId, ct)) return new(true);
        var original = await db.Payments.SingleOrDefaultAsync(p => p.Provider == Provider && p.PaymentCode == code, ct);
        if (original is null) { log.LogWarning("SePay transaction {Id}: unmatched code {Code}.", transfer.Id, code); return new(true); }
        var quote = await db.Quotes.SingleOrDefaultAsync(q => q.Id == original.QuoteId, ct);
        var order = quote is null ? null : await db.Orders.SingleOrDefaultAsync(o => o.Id == quote.OrderId, ct);
        if (quote is null || order is null) return new(false, HttpStatus: 503);
        var payment = original;
        // A second distinct transfer with the same code is a separate reconciliation item, not a duplicate webhook.
        if (original.ProviderTransactionId != null || original.Status is PaymentStatus.Succeeded or PaymentStatus.ReceivedUnapplied)
        {
            payment = new Payment { QuoteId = original.QuoteId, PaymentCode = "SEP" + Guid.NewGuid().ToString("N"),
                Provider = Provider, IdempotencyKey = Guid.NewGuid().ToString("N"), Amount = original.Amount,
                Currency = "VND", CreatedAt = now, Status = PaymentStatus.ReceivedUnapplied };
            db.Payments.Add(payment);
        }
        payment.ProviderTransactionId = transactionId;
        payment.ReceivedAmount = transfer.TransferAmount;
        payment.ReceivedCurrency = "VND";
        payment.PaidAt = now; payment.VerifiedAt = now;
        var competing = await db.Payments.AnyAsync(p => p.QuoteId == quote.Id && p.Id != original.Id &&
            (p.Status == PaymentStatus.Pending || p.Status == PaymentStatus.Succeeded || p.Status == PaymentStatus.ReceivedUnapplied), ct);
        var canApply = ReferenceEquals(payment, original) && original.Status == PaymentStatus.Pending &&
            original.ExpiresAt > now && quote.Status == QuoteStatus.Accepted && order.Status == OrderStatus.AwaitingPayment &&
            transfer.TransferAmount == original.Amount && quote.TotalAmount == original.Amount && !competing;
        if (canApply)
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.ReconciliationStatus = ReconciliationStatus.None;
            order.Status = OrderStatus.Paid; order.UpdatedAt = now; order.ConcurrencyToken = Guid.NewGuid().ToString("N");
            db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, PreviousStatus = OrderStatus.AwaitingPayment,
                NewStatus = OrderStatus.Paid, ChangedAt = now, Note = TestMode ? "SePay Test mode: giao dịch mô phỏng đã xác minh." : "SePay: đã xác minh chữ ký và số tiền chuyển khoản." });
        }
        else
        {
            payment.Status = PaymentStatus.ReceivedUnapplied;
            payment.ReconciliationStatus = ReconciliationStatus.Required;
            payment.ReconciliationNote = "SePay: sai số tiền, giao dịch đến muộn, trùng mã hoặc đơn không còn đủ điều kiện; cần đối soát.";
        }
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return new(true, canApply ? order.Id : null); }
        catch (DbUpdateException ex) { log.LogWarning(ex, "SePay transaction {Id} needs retry.", transfer.Id); return new(false, HttpStatus: 503); }
    }
}

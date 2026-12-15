using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class QuoteVouchers(AppDbContext db, TimeProvider clock)
{
    public const int MaxCodeLength = 100;

    // Staff path: a voucher is chosen while the quote is still a draft.
    public Task<QuoteVoucherResult> PreviewAsync(int quoteId, string? code, CancellationToken cancellationToken) =>
        EvaluateAsync(quoteId, code, null, cancellationToken);

    public Task<QuoteVoucherResult> ApplyAsync(int quoteId, string? code, CancellationToken cancellationToken) =>
        SaveAsync(quoteId, code, null, cancellationToken);

    // Customer path: the owner applies or removes a code on a sent quote before accepting it.
    public Task<QuoteVoucherResult> PreviewForCustomerAsync(string userId, int quoteId, string? code,
        CancellationToken cancellationToken) => EvaluateAsync(quoteId, code, userId, cancellationToken);

    public Task<QuoteVoucherResult> ApplyForCustomerAsync(string userId, int quoteId, string? code,
        CancellationToken cancellationToken) => SaveAsync(quoteId, code, userId, cancellationToken);

    /// <summary>
    /// Checkout path: no order or quote exists yet, so the code is priced against the cart's reference subtotal.
    /// The same rules run again when staff build the quote and when the customer accepts it.
    /// </summary>
    public async Task<QuoteVoucherResult> PreviewForCheckoutAsync(string userId, string? code, long referenceSubtotal,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Price(null, referenceSubtotal, 0, 0);
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        if (normalizedCode.Length > MaxCodeLength)
        {
            return new(QuoteVoucherStatus.CodeNotFound);
        }

        var voucher = await db.Vouchers.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Code == normalizedCode, cancellationToken);
        return await CalculateAsync(voucher, referenceSubtotal, 0, 0, userId, cancellationToken);
    }

    /// <summary>
    /// GD7-02: public codes the customer can pick at checkout, so they do not have to guess a code.
    /// Each code goes through the same rules as a typed code; codes the customer can no longer use are left out.
    /// </summary>
    public async Task<IReadOnlyList<AvailableVoucher>> PublicForCheckoutAsync(string userId, long referenceSubtotal,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var candidates = await db.Vouchers.AsNoTracking()
            .Where(item => item.IsPublic && item.IsActive && item.StartAt <= now && item.EndAt > now)
            .OrderBy(item => item.MinimumOrderAmount).ThenBy(item => item.Code)
            .Take(8)
            .ToListAsync(cancellationToken);
        var vi = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");
        var list = new List<AvailableVoucher>();
        foreach (var voucher in candidates)
        {
            var result = await CalculateAsync(voucher, referenceSubtotal, 0, 0, userId, cancellationToken);
            // The minimum is checked before the usage limits, so a code below the minimum is also checked
            // at the minimum amount: a code the customer has used up is not shown at all.
            var limits = result.Status == QuoteVoucherStatus.BelowMinimum
                ? (await CalculateAsync(voucher, voucher.MinimumOrderAmount, 0, 0, userId, cancellationToken)).Status
                : result.Status;
            if (limits is QuoteVoucherStatus.UsageLimitReached or QuoteVoucherStatus.PerUserLimitReached) continue;
            var benefit = voucher.DiscountType == DiscountType.Percentage
                ? $"Giảm {voucher.DiscountValue}%" + (voucher.MaximumDiscountAmount is long cap ? $", tối đa {cap.ToString("N0", vi)} ₫" : "")
                : $"Giảm {voucher.DiscountValue.ToString("N0", vi)} ₫";
            var condition = voucher.MinimumOrderAmount > 0
                ? $"Đơn từ {voucher.MinimumOrderAmount.ToString("N0", vi)} ₫"
                : "Không yêu cầu giá trị tối thiểu";
            string? note = result.Status switch
            {
                QuoteVoucherStatus.Ready => null,
                QuoteVoucherStatus.BelowMinimum =>
                    $"Mua thêm {(voucher.MinimumOrderAmount - referenceSubtotal).ToString("N0", vi)} ₫ để dùng mã này",
                _ => Describe(result.Status)
            };
            list.Add(new AvailableVoucher(voucher.Code, voucher.Name, benefit, condition,
                voucher.EndAt, result.Status == QuoteVoucherStatus.Ready, note));
        }
        return list;
    }

    /// <summary>
    /// Runs inside the caller's transaction when the customer accepts a quote.
    /// The voucher must still be valid and must still give the discount stored on the quote.
    /// </summary>
    public async Task<QuoteVoucherStatus> RecheckForAcceptAsync(Quote quote, string userId, CancellationToken cancellationToken)
    {
        if (quote.VoucherId is null)
        {
            return QuoteVoucherStatus.Ready;
        }

        var voucher = await db.Vouchers.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == quote.VoucherId, cancellationToken);
        var result = await CalculateAsync(voucher, quote.Subtotal, quote.ShippingFeeAmount + quote.ImportFeeAmount, quote.OrderId, userId,
            cancellationToken);
        if (result.Pricing is not { } pricing)
        {
            return result.Status;
        }

        return pricing.DiscountAmount == quote.DiscountAmount ? QuoteVoucherStatus.Ready : QuoteVoucherStatus.DiscountChanged;
    }

    /// <summary>
    /// Runs inside the caller's write transaction right before a Payment is created.
    /// The accepted amount stays as confirmed; only the usage limits are checked again (DATABASE_DESIGN 4.5.3).
    /// </summary>
    public async Task<QuoteVoucherStatus> RecheckUsageAsync(Quote quote, string userId, CancellationToken cancellationToken)
    {
        if (quote.VoucherId is null)
        {
            return QuoteVoucherStatus.Ready;
        }

        var voucher = await db.Vouchers.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == quote.VoucherId, cancellationToken);
        return voucher is null
            ? QuoteVoucherStatus.CodeNotFound
            : await CheckUsageAsync(voucher, quote.OrderId, userId, cancellationToken);
    }

    /// <summary>Number of orders that have used each voucher (paid or with a pending payment).</summary>
    public async Task<IReadOnlyDictionary<int, int>> CountUsageAsync(CancellationToken cancellationToken)
    {
        var rows = await UsedQuotes()
            .Select(quote => new { VoucherId = quote.VoucherId!.Value, quote.OrderId })
            .Distinct()
            .ToListAsync(cancellationToken);
        return rows.GroupBy(row => row.VoucherId).ToDictionary(group => group.Key, group => group.Count());
    }

    private async Task<QuoteVoucherResult> EvaluateAsync(int quoteId, string? code, string? customerUserId,
        CancellationToken cancellationToken)
    {
        var quote = await (from item in db.Quotes.AsNoTracking()
                           join order in db.Orders.AsNoTracking() on item.OrderId equals order.Id
                           where item.Id == quoteId
                           select new
                           {
                               item.Status, item.Subtotal, Fees = item.ShippingFeeAmount + item.ImportFeeAmount, item.OrderId, item.ExpiresAt,
                               order.UserId, OrderStatus = order.Status
                           })
            .SingleOrDefaultAsync(cancellationToken);
        if (quote is null || (customerUserId is not null && quote.UserId != customerUserId))
        {
            return new(QuoteVoucherStatus.QuoteNotFound);
        }

        if (customerUserId is null)
        {
            if (quote.Status != QuoteStatus.Draft)
            {
                return new(QuoteVoucherStatus.QuoteNotDraft);
            }
        }
        else if (quote.Status != QuoteStatus.Sent || quote.OrderStatus != OrderStatus.AwaitingQuoteConfirmation ||
                 (quote.ExpiresAt.HasValue && quote.ExpiresAt.Value <= clock.GetUtcNow().UtcDateTime))
        {
            return new(QuoteVoucherStatus.QuoteLocked);
        }

        Voucher? voucher = null;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            if (normalizedCode.Length > MaxCodeLength)
            {
                return new(QuoteVoucherStatus.CodeNotFound);
            }

            voucher = await db.Vouchers.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Code == normalizedCode, cancellationToken);
            if (voucher is null)
            {
                return new(QuoteVoucherStatus.CodeNotFound);
            }
        }

        return voucher is null
            ? Price(null, quote.Subtotal, quote.Fees, 0)
            : await CalculateAsync(voucher, quote.Subtotal, quote.Fees, quote.OrderId, quote.UserId,
                cancellationToken);
    }

    private async Task<QuoteVoucherResult> CalculateAsync(Voucher? voucher, long subtotal, long shippingFee, int orderId,
        string userId, CancellationToken cancellationToken)
    {
        if (voucher is null)
        {
            return new(QuoteVoucherStatus.CodeNotFound);
        }
        if (!voucher.IsActive)
        {
            return new(QuoteVoucherStatus.Inactive);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (now < voucher.StartAt || now >= voucher.EndAt)
        {
            return new(QuoteVoucherStatus.OutsideValidity);
        }
        if (subtotal < voucher.MinimumOrderAmount)
        {
            return new(QuoteVoucherStatus.BelowMinimum);
        }

        var usage = await CheckUsageAsync(voucher, orderId, userId, cancellationToken);
        if (usage != QuoteVoucherStatus.Ready)
        {
            return new(usage);
        }

        // Use integer arithmetic to round down and keep large valid subtotals from overflowing.
        var proposedDiscount = voucher.DiscountType == DiscountType.Percentage
            ? (long)((Int128)subtotal * voucher.DiscountValue / 100)
            : voucher.DiscountValue;
        var maximumDiscount = Math.Min(subtotal, voucher.MaximumDiscountAmount ?? subtotal);
        return Price(voucher, subtotal, shippingFee, Math.Min(proposedDiscount, maximumDiscount));
    }

    private static QuoteVoucherResult Price(Voucher? voucher, long subtotal, long shippingFee, long discount)
    {
        var discountedSubtotal = subtotal - discount;
        if (discountedSubtotal > long.MaxValue - shippingFee)
        {
            return new(QuoteVoucherStatus.TotalOutOfRange);
        }

        return new(QuoteVoucherStatus.Ready,
            new QuoteVoucherPricing(subtotal, shippingFee, discount, discountedSubtotal + shippingFee,
                voucher?.Id, voucher?.Code));
    }

    // A use counts once per order, and only when a payment succeeded or is still pending (it holds the use).
    // The current order is excluded so re-checking the same order never counts it twice.
    private async Task<QuoteVoucherStatus> CheckUsageAsync(Voucher voucher, int currentOrderId, string userId,
        CancellationToken cancellationToken)
    {
        if (voucher.UsageLimit is null && voucher.PerUserLimit is null)
        {
            return QuoteVoucherStatus.Ready;
        }

        var used = from quote in UsedQuotes()
                   join order in db.Orders on quote.OrderId equals order.Id
                   where quote.VoucherId == voucher.Id && quote.OrderId != currentOrderId
                   select new { quote.OrderId, order.UserId };

        if (voucher.UsageLimit is int totalLimit &&
            await used.Select(row => row.OrderId).Distinct().CountAsync(cancellationToken) >= totalLimit)
        {
            return QuoteVoucherStatus.UsageLimitReached;
        }
        if (voucher.PerUserLimit is int perUserLimit &&
            await used.Where(row => row.UserId == userId).Select(row => row.OrderId).Distinct()
                .CountAsync(cancellationToken) >= perUserLimit)
        {
            return QuoteVoucherStatus.PerUserLimitReached;
        }

        return QuoteVoucherStatus.Ready;
    }

    private IQueryable<Quote> UsedQuotes() =>
        db.Quotes.Where(quote => quote.VoucherId != null && db.Payments.Any(payment => payment.QuoteId == quote.Id &&
            (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded)));

    private async Task<QuoteVoucherResult> SaveAsync(int quoteId, string? code, string? customerUserId,
        CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var result = await EvaluateAsync(quoteId, code, customerUserId, cancellationToken);
        if (result.Pricing is not { } pricing)
        {
            return result;
        }

        var requiredStatus = customerUserId is null ? QuoteStatus.Draft : QuoteStatus.Sent;
        var updated = await db.Quotes
            .Where(quote => quote.Id == quoteId && quote.Status == requiredStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(quote => quote.VoucherId, pricing.VoucherId)
                .SetProperty(quote => quote.VoucherCodeSnapshot, pricing.VoucherCode)
                .SetProperty(quote => quote.DiscountAmount, pricing.DiscountAmount)
                .SetProperty(quote => quote.TotalAmount, pricing.TotalAmount), cancellationToken);
        if (updated != 1)
        {
            return new(customerUserId is null ? QuoteVoucherStatus.QuoteNotDraft : QuoteVoucherStatus.QuoteLocked);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    public static string Describe(QuoteVoucherStatus status) => status switch
    {
        QuoteVoucherStatus.Ready => "Mã giảm giá hợp lệ.",
        QuoteVoucherStatus.CodeNotFound => "Mã giảm giá không tồn tại.",
        QuoteVoucherStatus.Inactive => "Mã giảm giá đang tạm ngừng.",
        QuoteVoucherStatus.OutsideValidity => "Mã giảm giá chưa bắt đầu hoặc đã hết hạn.",
        QuoteVoucherStatus.BelowMinimum => "Tiền hàng chưa đạt giá trị tối thiểu của mã.",
        QuoteVoucherStatus.UsageLimitReached => "Mã giảm giá đã hết lượt sử dụng.",
        QuoteVoucherStatus.PerUserLimitReached => "Bạn đã dùng hết số lượt cho phép của mã này.",
        QuoteVoucherStatus.DiscountChanged => "Điều kiện mã giảm giá đã thay đổi. Hãy áp dụng lại mã trước khi xác nhận.",
        QuoteVoucherStatus.QuoteLocked => "Báo giá không còn ở trạng thái chờ xác nhận nên không thể đổi mã.",
        QuoteVoucherStatus.TotalOutOfRange => "Tổng tiền vượt giới hạn cho phép.",
        _ => "Không thể áp dụng mã giảm giá cho báo giá này."
    };
}

public enum QuoteVoucherStatus
{
    Ready,
    QuoteNotFound,
    QuoteNotDraft,
    CodeNotFound,
    Inactive,
    OutsideValidity,
    BelowMinimum,
    TotalOutOfRange,
    UsageLimitReached,
    PerUserLimitReached,
    DiscountChanged,
    QuoteLocked
}

public sealed record QuoteVoucherPricing(long Subtotal, long ShippingFeeAmount, long DiscountAmount, long TotalAmount,
    int? VoucherId, string? VoucherCode);

public sealed record AvailableVoucher(string Code, string Name, string Benefit, string Condition, DateTime EndAt,
    bool Usable, string? Note);

public sealed record QuoteVoucherResult(QuoteVoucherStatus Status, QuoteVoucherPricing? Pricing = null);

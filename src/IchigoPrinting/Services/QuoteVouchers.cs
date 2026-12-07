using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class QuoteVouchers(AppDbContext db, TimeProvider clock)
{
    public async Task<QuoteVoucherResult> PreviewAsync(int quoteId, string? code, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes.AsNoTracking()
            .Where(item => item.Id == quoteId)
            .Select(item => new { item.Status, item.Subtotal, item.ShippingFeeAmount })
            .SingleOrDefaultAsync(cancellationToken);
        if (quote is null)
        {
            return new(QuoteVoucherStatus.QuoteNotFound);
        }
        if (quote.Status != QuoteStatus.Draft)
        {
            return new(QuoteVoucherStatus.QuoteNotDraft);
        }

        Voucher? voucher = null;
        long discount = 0;
        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            voucher = await db.Vouchers.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Code == normalizedCode, cancellationToken);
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
            if (quote.Subtotal < voucher.MinimumOrderAmount)
            {
                return new(QuoteVoucherStatus.BelowMinimum);
            }

            // Use integer arithmetic to round down and keep large valid subtotals from overflowing.
            var proposedDiscount = voucher.DiscountType == DiscountType.Percentage
                ? (long)((Int128)quote.Subtotal * voucher.DiscountValue / 100)
                : voucher.DiscountValue;
            var maximumDiscount = Math.Min(quote.Subtotal, voucher.MaximumDiscountAmount ?? quote.Subtotal);
            discount = Math.Min(proposedDiscount, maximumDiscount);
        }

        var discountedSubtotal = quote.Subtotal - discount;
        if (discountedSubtotal > long.MaxValue - quote.ShippingFeeAmount)
        {
            return new(QuoteVoucherStatus.TotalOutOfRange);
        }

        return new(QuoteVoucherStatus.Ready,
            new QuoteVoucherPricing(quote.Subtotal, quote.ShippingFeeAmount, discount,
                discountedSubtotal + quote.ShippingFeeAmount, voucher?.Id, voucher?.Code));
    }

    public async Task<QuoteVoucherResult> ApplyAsync(int quoteId, string? code, CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        var result = await PreviewAsync(quoteId, code, cancellationToken);
        if (result.Pricing is not { } pricing)
        {
            return result;
        }

        var updated = await db.Quotes
            .Where(quote => quote.Id == quoteId && quote.Status == QuoteStatus.Draft)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(quote => quote.VoucherId, pricing.VoucherId)
                .SetProperty(quote => quote.VoucherCodeSnapshot, pricing.VoucherCode)
                .SetProperty(quote => quote.DiscountAmount, pricing.DiscountAmount)
                .SetProperty(quote => quote.TotalAmount, pricing.TotalAmount), cancellationToken);
        if (updated != 1)
        {
            return new(QuoteVoucherStatus.QuoteNotDraft);
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }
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
    TotalOutOfRange
}

public sealed record QuoteVoucherPricing(long Subtotal, long ShippingFeeAmount, long DiscountAmount, long TotalAmount,
    int? VoucherId, string? VoucherCode);

public sealed record QuoteVoucherResult(QuoteVoucherStatus Status, QuoteVoucherPricing? Pricing = null);

using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum QuoteSaveStatus
{
    Success, NotFound, NotEligible, InvalidInput, MissingShippingSnapshot,
    InvalidVoucher, PendingPayment, Conflict
}

public sealed class QuotationService(
    AppDbContext db,
    QuoteVouchers vouchers,
    TimeProvider clock,
    ShippingPricing? shippingPricing = null)
{
    public async Task<IReadOnlyList<AdminQuoteOrderRow>> GetOrdersAsync(CancellationToken ct)
    {
        var orders = await db.Orders.AsNoTracking()
            .Where(order => order.Status == OrderStatus.PendingReview ||
                            order.Status == OrderStatus.AwaitingQuoteConfirmation)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new
            {
                order.Id, order.OrderCode, order.Status, order.CreatedAt,
                CustomerName = db.Users.Where(user => user.Id == order.UserId)
                    .Select(user => user.FullName ?? user.Email ?? user.UserName ?? "Khách hàng")
                    .FirstOrDefault()!,
                Quote = db.Quotes.Where(quote => quote.OrderId == order.Id)
                    .OrderByDescending(quote => quote.VersionNumber)
                    .Select(quote => new { quote.VersionNumber, quote.Status }).FirstOrDefault()
            })
            .ToListAsync(ct);

        return orders.Select(order => new AdminQuoteOrderRow(
            order.Id, order.OrderCode, order.CustomerName, order.Status,
            order.Quote?.VersionNumber, order.Quote?.Status, order.CreatedAt)).ToList();
    }

    public async Task<QuoteEditorData?> GetEditorAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null || order.Status is not (OrderStatus.PendingReview or OrderStatus.AwaitingQuoteConfirmation))
            return null;

        var items = await db.OrderItems.AsNoTracking().Where(item => item.OrderId == orderId)
            .OrderBy(item => item.Id).ToListAsync(ct);
        var itemIds = items.Select(item => item.Id).ToArray();
        var revisions = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => itemIds.Contains(revision.OrderItemId))
            .OrderByDescending(revision => revision.RevisionNumber)
            .ToListAsync(ct);
        var latest = revisions.GroupBy(revision => revision.OrderItemId)
            .ToDictionary(group => group.Key, group => group.First());
        var latestQuote = await db.Quotes.AsNoTracking().Where(quote => quote.OrderId == orderId)
            .OrderByDescending(quote => quote.VersionNumber).FirstOrDefaultAsync(ct);
        var currentImportFee = latestQuote?.ImportFeeAmount;
        var currentPrices = latestQuote is null
            ? new Dictionary<int, long>()
            : await db.QuoteItems.AsNoTracking().Where(item => item.QuoteId == latestQuote.Id)
                .ToDictionaryAsync(item => item.OrderItemId, item => item.UnitPrice, ct);

        var lines = items.Where(item => latest.ContainsKey(item.Id)).Select(item =>
        {
            var revision = latest[item.Id];
            return new QuoteEditorLine(item.Id, revision.Id, revision.ProductNameSnapshot,
                revision.SizeSnapshot, revision.MaterialSnapshot, revision.Quantity,
                revision.ReferenceUnitPriceSnapshot,
                currentPrices.TryGetValue(item.Id, out var price) ? price : null);
        }).ToList();

        // The order always holds the current delivery (BR08); staff change it on the order page, not here.
        return new QuoteEditorData(order.Id, order.OrderCode, order.Status,
            order.RecipientName, order.PhoneNumber, order.ProvinceOrCity, order.Ward, order.AddressLine,
            order.ShippingRegionCodeSnapshot, order.ShippingFeeAmountSnapshot,
            latestQuote?.Id, latestQuote?.VersionNumber, latestQuote?.VoucherCodeSnapshot, lines,
            order.DeliveryMethod, order.ShippingFeeOriginalSnapshot ?? order.ShippingFeeAmountSnapshot, order.ShippingFeeIsEstimate)
        {
            CurrentImportFee = currentImportFee,
            VatRatePercent = TaxPolicy.VatRatePercent(clock.GetUtcNow().UtcDateTime)
        };
    }

    public async Task<QuoteSaveStatus> SaveAndSendAsync(int orderId, string staffUserId,
        QuoteSaveForm form, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(staffUserId) ||
            form.Note?.Length > 500 ||
            form.Lines is null ||
            form.Lines.Count == 0 ||
            form.Lines.Any(line => line.OrderItemId <= 0 ||
                line.UnitPrice is < IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MinimumUnitPrice
                    or > IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumUnitPrice) ||
            form.ImportFeeAmount is < 0 or > IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee)
            return QuoteSaveStatus.InvalidInput;

        // A fee that was only an estimate (GHN did not answer at checkout) is priced again now, outside the transaction.
        ShippingPrice? confirmed = null;
        var snapshot = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (shippingPricing is not null && snapshot is { ShippingFeeIsEstimate: true, DeliveryMethod: DeliveryMethod.HomeDelivery,
                CarrierProvinceId: int provinceId, CarrierWardId: int wardId })
        {
            var parcelLines = await db.OrderItemRevisions.AsNoTracking()
                .Where(revision => db.OrderItems.Any(item => item.Id == revision.OrderItemId && item.OrderId == orderId))
                .Select(revision => new { revision.OrderItemId, revision.RevisionNumber, revision.Quantity })
                .ToListAsync(ct);
            var quantity = parcelLines.GroupBy(revision => revision.OrderItemId)
                .Sum(group => (long)group.OrderByDescending(revision => revision.RevisionNumber).First().Quantity);
            var price = await shippingPricing.PriceAsync(DeliveryMethod.HomeDelivery, provinceId, wardId, snapshot.AddressLine,
                quantity, 0, ct);
            if (price is { Ok: true, IsEstimate: false }) confirmed = price;
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return QuoteSaveStatus.NotFound;
        if (order.Status is not (OrderStatus.PendingReview or OrderStatus.AwaitingQuoteConfirmation))
            return QuoteSaveStatus.NotEligible;

        var unresolvedQuoteIds = db.Quotes.Where(quote => quote.OrderId == orderId).Select(quote => quote.Id);
        if (await db.Payments.AnyAsync(payment => unresolvedQuoteIds.Contains(payment.QuoteId) &&
                (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded ||
                 payment.Status == PaymentStatus.ReceivedUnapplied), ct))
            return QuoteSaveStatus.PendingPayment;

        var items = await db.OrderItems.Where(item => item.OrderId == orderId).OrderBy(item => item.Id).ToListAsync(ct);
        if (items.Count == 0 || form.Lines.Count != items.Count ||
            form.Lines.Select(line => line.OrderItemId).Distinct().Count() != items.Count ||
            !form.Lines.Select(line => line.OrderItemId).OrderBy(id => id).SequenceEqual(items.Select(item => item.Id)))
            return QuoteSaveStatus.InvalidInput;

        var itemIds = items.Select(item => item.Id).ToArray();
        var revisions = await db.OrderItemRevisions.Where(revision => itemIds.Contains(revision.OrderItemId))
            .OrderByDescending(revision => revision.RevisionNumber).ToListAsync(ct);
        var latest = revisions.GroupBy(revision => revision.OrderItemId)
            .ToDictionary(group => group.Key, group => group.First());
        if (latest.Count != items.Count || latest.Values.Any(revision => revision.ReviewStatus != DesignReviewStatus.Approved))
            return QuoteSaveStatus.NotEligible;

        foreach (var revision in latest.Values)
        {
            var approvedSides = await db.DesignFiles.Where(file =>
                    file.OrderItemRevisionId == revision.Id && file.ReviewStatus == DesignReviewStatus.Approved)
                .Select(file => file.Side).ToListAsync(ct);
            if (!approvedSides.Contains(PrintSide.Front) ||
                (revision.PrintSidesSnapshot == 2 && !approvedSides.Contains(PrintSide.Back)))
                return QuoteSaveStatus.NotEligible;
        }

        var previousQuote = await db.Quotes.Where(quote => quote.OrderId == orderId)
            .OrderByDescending(quote => quote.VersionNumber).FirstOrDefaultAsync(ct);
        var activeQuote = await db.Quotes.Where(quote => quote.OrderId == orderId &&
                (quote.Status == QuoteStatus.Draft || quote.Status == QuoteStatus.Sent ||
                 quote.Status == QuoteStatus.Accepted))
            .OrderByDescending(quote => quote.VersionNumber).FirstOrDefaultAsync(ct);
        if (previousQuote?.Id != form.ExpectedQuoteId)
            return QuoteSaveStatus.Conflict;
        if (confirmed is not null && order.ShippingFeeIsEstimate)
        {
            order.ShippingRegionCodeSnapshot = confirmed.RegionCode;
            order.ShippingFeeOriginalSnapshot = confirmed.OriginalFee;
            order.ShippingFeeAmountSnapshot = confirmed.OriginalFee;
            order.ShippingFeeIsEstimate = false;
        }
        // Delivery always comes from the order. Demo orders seeded before this change may only have it on the quote.
        var regionCode = order.ShippingRegionCodeSnapshot ?? previousQuote?.ShippingRegionCodeSnapshot;
        var originalFee = order.ShippingFeeOriginalSnapshot ?? order.ShippingFeeAmountSnapshot ??
                          (previousQuote is null ? null : (long?)(previousQuote.ShippingFeeAmount + previousQuote.ShippingSupportAmount));
        if (string.IsNullOrWhiteSpace(regionCode) || originalFee is not long shippingOriginal)
            return QuoteSaveStatus.MissingShippingSnapshot;
        var address = new DeliveryAddress(order.RecipientName, order.PhoneNumber, order.ProvinceOrCity, order.Ward, order.AddressLine);

        var prices = form.Lines.ToDictionary(line => line.OrderItemId, line => line.UnitPrice);
        Int128 subtotalWide = 0;
        foreach (var item in items)
        {
            if (!latest.TryGetValue(item.Id, out var revision) ||
                (Int128)prices[item.Id] * revision.Quantity > long.MaxValue)
                return QuoteSaveStatus.InvalidInput;
            subtotalWide += (Int128)prices[item.Id] * revision.Quantity;
            if (subtotalWide > long.MaxValue) return QuoteSaveStatus.InvalidInput;
        }
        var subtotal = (long)subtotalWide;
        // Free shipping programs are checked against the quoted goods amount (before any voucher), at the time of the quote.
        var innerCity = order.CarrierWardId is int ward && shippingPricing is not null && (await shippingPricing.InnerWardIdsAsync(ct)).Contains(ward);
        var (support, program) = shippingPricing is null ? (0L, (string?)null) : await shippingPricing.SupportAsync(shippingOriginal, subtotal, innerCity, ct);
        var shippingAmount = shippingOriginal - support;
        order.ShippingFeeAmountSnapshot = shippingAmount;
        order.ShippingFeeOriginalSnapshot = shippingOriginal;
        var importFee = form.ImportFeeAmount;
        if (subtotal > long.MaxValue - shippingAmount - importFee) return QuoteSaveStatus.InvalidInput;

        var now = clock.GetUtcNow().UtcDateTime;
        if (activeQuote is not null)
        {
            activeQuote.Status = QuoteStatus.Superseded;
            activeQuote.SupersededAt = now;
        }
        var quote = new Quote
        {
            OrderId = orderId,
            VersionNumber = (await db.Quotes.Where(item => item.OrderId == orderId)
                .Select(item => (int?)item.VersionNumber).MaxAsync(ct) ?? 0) + 1,
            Status = QuoteStatus.Draft,
            Subtotal = subtotal,
            DiscountAmount = 0,
            ShippingRegionCodeSnapshot = regionCode,
            ShippingFeeAmount = shippingAmount,
            ShippingSupportAmount = support,
            ImportFeeAmount = importFee,
            VatRatePercent = TaxPolicy.VatRatePercent(clock.GetUtcNow().UtcDateTime),
            RecipientNameSnapshot = address.RecipientName,
            PhoneNumberSnapshot = address.PhoneNumber,
            ProvinceOrCitySnapshot = address.ProvinceOrCity,
            WardSnapshot = address.Ward,
            AddressLineSnapshot = address.AddressLine,
            TotalAmount = subtotal + importFee + shippingAmount,
            CreatedByUserId = staffUserId,
            CreatedAt = now,
            Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim()
        };
        if (program is not null)
        {
            var supportNote = $"Hỗ trợ phí giao hàng {support.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("vi-VN"))} ₫ theo chương trình {program}.";
            quote.Note = quote.Note is null ? supportNote : quote.Note + " " + supportNote;
        }
        db.Quotes.Add(quote);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return QuoteSaveStatus.Conflict;
        }
        catch (DbUpdateException exception) when (IsSqliteUniqueConstraint(exception))
        {
            return QuoteSaveStatus.Conflict;
        }
        foreach (var item in items)
        {
            var revision = latest[item.Id];
            db.QuoteItems.Add(new QuoteItem
            {
                QuoteId = quote.Id,
                OrderId = orderId,
                OrderItemId = item.Id,
                OrderItemRevisionId = revision.Id,
                UnitPrice = prices[item.Id],
                LineTotal = prices[item.Id] * revision.Quantity
            });
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return QuoteSaveStatus.Conflict;
        }
        catch (DbUpdateException exception) when (IsSqliteUniqueConstraint(exception))
        {
            return QuoteSaveStatus.Conflict;
        }

        var requestedVoucherCode = previousQuote is null
            ? order.RequestedVoucherCode
            : previousQuote.VoucherCodeSnapshot;
        var voucherResult = await vouchers.ApplyAsync(quote.Id, requestedVoucherCode, ct);
        string? voucherNote = null;
        if (voucherResult.Status != QuoteVoucherStatus.Ready && !string.IsNullOrWhiteSpace(requestedVoucherCode) &&
            voucherResult.Status is not (QuoteVoucherStatus.TotalOutOfRange or QuoteVoucherStatus.QuoteNotDraft))
        {
            // The code the customer asked for no longer applies (expired, paused, used up...). The quote is still sent,
            // without a discount, and says why so the customer is not surprised by the total.
            voucherNote = $"Mã giảm giá {requestedVoucherCode.Trim().ToUpperInvariant()} không được áp dụng: " +
                          QuoteVouchers.Describe(voucherResult.Status);
            voucherResult = await vouchers.ApplyAsync(quote.Id, null, ct);
        }
        if (voucherResult.Status != QuoteVoucherStatus.Ready || voucherResult.Pricing is not { } pricing)
            return QuoteSaveStatus.InvalidVoucher;
        if (voucherNote is not null)
            quote.Note = string.IsNullOrWhiteSpace(quote.Note) ? voucherNote : quote.Note + " " + voucherNote;
        quote.VoucherId = pricing.VoucherId;
        quote.VoucherCodeSnapshot = pricing.VoucherCode;
        quote.DiscountAmount = pricing.DiscountAmount;
        quote.TotalAmount = pricing.TotalAmount;
        quote.Status = QuoteStatus.Sent;
        quote.SentAt = now;

        var previousStatus = order.Status;
        order.Status = OrderStatus.AwaitingQuoteConfirmation;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = previousStatus,
            NewStatus = OrderStatus.AwaitingQuoteConfirmation, ChangedByUserId = staffUserId,
            ChangedAt = now, Note = $"Đã gửi báo giá phiên bản {quote.VersionNumber}." + (voucherNote is null ? "" : " " + voucherNote)
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return QuoteSaveStatus.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return QuoteSaveStatus.Conflict;
        }
        catch (DbUpdateException exception) when (IsSqliteUniqueConstraint(exception))
        {
            return QuoteSaveStatus.Conflict;
        }
    }

    private static bool IsSqliteUniqueConstraint(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: 1555 or 2067 };

    private sealed record DeliveryAddress(
        string RecipientName, string PhoneNumber, string ProvinceOrCity, string Ward, string AddressLine);
}

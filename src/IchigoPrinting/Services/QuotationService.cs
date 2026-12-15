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
    ShippingPricing? shippingPricing = null,
    IConfiguration? configuration = null)
{
    private readonly ImportCostPolicy importCosts = ImportCostPolicy.From(configuration);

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
        var currentPrices = latestQuote is null
            ? new Dictionary<int, long>()
            : await db.QuoteItems.AsNoTracking().Where(item => item.QuoteId == latestQuote.Id)
                .ToDictionaryAsync(item => item.OrderItemId, item => item.UnitPrice, ct);

        var productIds = latest.Values.Select(revision => revision.ProductId).Distinct().ToArray();
        var slugs = await db.Products.AsNoTracking().Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, product => product.Slug, ct);
        var lines = items.Where(item => latest.ContainsKey(item.Id)).Select(item =>
        {
            var revision = latest[item.Id];
            var slug = slugs.GetValueOrDefault(revision.ProductId);
            var profile = importCosts.ProfileFor(slug);
            return new QuoteEditorLine(item.Id, revision.Id, revision.ProductNameSnapshot,
                revision.SizeSnapshot, revision.MaterialSnapshot, revision.Quantity,
                revision.ReferenceUnitPriceSnapshot,
                currentPrices.TryGetValue(item.Id, out var price) ? price : null)
            {
                HsCode = profile?.HsCode,
                MfnDutyPercent = profile?.MfnDutyPercent ?? 0,
                VkftaDutyPercent = profile?.VkftaDutyPercent ?? 0,
                GramsPerUnit = importCosts.GramsPerUnit(slug)
            };
        }).ToList();
        var vatRate = TaxPolicy.VatRatePercent(clock.GetUtcNow().UtcDateTime);
        var weight = lines.Sum(line => (long)line.GramsPerUnit * line.Quantity);
        decimal Duty(bool origin) => lines.Sum(line => ImportCostPolicy.LineDuty(
            (line.CurrentUnitPrice ?? line.ReferenceUnitPrice) * line.Quantity, vatRate,
            origin ? line.VkftaDutyPercent : line.MfnDutyPercent));
        // A quote made since GD7-04 carries its breakdown and duty note. An older quote with a fee shows that fee
        // as freight; an older quote without a fee starts from the suggestion.
        long? currentShipping = null, currentDuty = null;
        var currentHasOrigin = true;
        if (latestQuote is { ImportDutyNote: not null })
        {
            currentShipping = latestQuote.InternationalShippingAmount;
            currentDuty = latestQuote.ImportDutyAmount;
            currentHasOrigin = latestQuote.ImportDutyNote != ImportCostPolicy.DutyNote(false);
        }
        else if (latestQuote is { ImportFeeAmount: > 0 })
        {
            currentShipping = latestQuote.ImportFeeAmount;
            currentDuty = 0;
        }

        // The order always holds the current delivery (BR08); staff change it on the order page, not here.
        return new QuoteEditorData(order.Id, order.OrderCode, order.Status,
            order.RecipientName, order.PhoneNumber, order.ProvinceOrCity, order.Ward, order.AddressLine,
            order.ShippingRegionCodeSnapshot, order.ShippingFeeAmountSnapshot,
            latestQuote?.Id, latestQuote?.VersionNumber, latestQuote?.VoucherCodeSnapshot, lines,
            order.DeliveryMethod, order.ShippingFeeOriginalSnapshot ?? order.ShippingFeeAmountSnapshot, order.ShippingFeeIsEstimate)
        {
            CurrentShipping = currentShipping,
            CurrentDuty = currentDuty,
            CurrentHasOrigin = currentHasOrigin,
            WeightGrams = weight,
            RatePerKg = importCosts.RatePerKg,
            SuggestedShipping = importCosts.Freight(weight),
            SuggestedDutyWithOrigin = ImportCostPolicy.RoundDuty(Duty(true)),
            SuggestedDutyWithoutOrigin = ImportCostPolicy.RoundDuty(Duty(false)),
            VatRatePercent = vatRate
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
            form.InternationalShippingAmount is < 0 or > IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee ||
            form.ImportDutyAmount is < 0 or > IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee ||
            form.ImportFeeAmount > IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee)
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
            InternationalShippingAmount = form.InternationalShippingAmount,
            ImportDutyAmount = form.ImportDutyAmount,
            ImportDutyNote = ImportCostPolicy.DutyNote(form.HasOriginCertificate),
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

/// <summary>Import data for one product: HS code, duty rates and estimated weight of one unit with packing.</summary>
public sealed record ImportProfile(string HsCode, decimal MfnDutyPercent, decimal VkftaDutyPercent, int GramsPerUnit);

/// <summary>
/// GD7-04 business rule for the Korea to Vietnam part of a quote, worked out line by line.
/// Air freight = estimated weight x rate per kg, rounded up to 1,000 VND.
/// Default rate 90,000 VND/kg: Now Express Korea to Vietnam air tier 4-10 kg (nowexpress.vn, December 2026).
/// Import duty = customs value x rate of the product's HS code: VKFTA rate (0% for every product below)
/// when the batch has a certificate of origin form VK, otherwise the MFN rate.
/// Without the Korean printer's invoice in the system, the customs value is estimated as the printing amount
/// before VAT, which is above the real purchase value, so the estimate never under-charges; staff correct it
/// from the customs declaration. Import VAT is not charged to the customer: Ichigo deducts it as input VAT and
/// the customer pays the output VAT already included in the prices.
/// Rates: caselaw.vn HS lookup, 2026 tariff. Weights: estimates for the shop's standard sizes with packing.
/// </summary>
public sealed class ImportCostPolicy(long ratePerKg, int fallbackGramsPerUnit)
{
    private static readonly IReadOnlyDictionary<string, ImportProfile> Profiles = new Dictionary<string, ImportProfile>
    {
        // 6307.90.90 other made up textile articles: MFN 20%, VKFTA 0%.
        ["fabric-slogan"] = new("6307.90.90", 20, 0, 60),
        ["custom-printed-slogan"] = new("6307.90.90", 20, 0, 60),
        // 3926.90.99 other articles of plastics (hand fan, keychain): MFN 12%, VKFTA 0%.
        ["uchiwa-fan"] = new("3926.90.99", 12, 0, 45),
        ["acrylic-keychain"] = new("3926.90.99", 12, 0, 20),
        // 3926.40.00 statuettes and other ornamental articles of plastics: MFN 20%, VKFTA 0%.
        ["acrylic-standee"] = new("3926.40.00", 20, 0, 80),
        // 7117.19.90 imitation jewellery of base metal (pin badge): MFN 25%, VKFTA 0%.
        ["custom-badge"] = new("7117.19.90", 25, 0, 15),
        // 4911.91.99 printed pictures and photographs: MFN 20%, VKFTA 0%.
        ["photocard-set"] = new("4911.91.99", 20, 0, 30),
        // 4909.00.00 printed postcards: MFN 20%, VKFTA 0%.
        ["photo-print-postcard"] = new("4909.00.00", 20, 0, 10)
    };

    public long RatePerKg { get; } = ratePerKg;
    public int FallbackGramsPerUnit { get; } = fallbackGramsPerUnit;

    public static ImportCostPolicy From(IConfiguration? configuration) => new(
        Read(configuration, "ImportFee:RatePerKg", 90_000),
        (int)Read(configuration, "Ghn:GramsPerItem", 100));

    public ImportProfile? ProfileFor(string? productSlug) =>
        productSlug is not null && Profiles.TryGetValue(productSlug, out var profile) ? profile : null;

    public int GramsPerUnit(string? productSlug) => ProfileFor(productSlug)?.GramsPerUnit ?? FallbackGramsPerUnit;

    public long Freight(long weightGrams)
    {
        if (weightGrams <= 0) return 0;
        var freight = (long)Math.Ceiling(weightGrams * (decimal)RatePerKg / 1000m / 1000m) * 1000;
        return Math.Min(freight, IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee);
    }

    /// <summary>Duty for one line. The printing amount includes VAT, so VAT is taken out first.</summary>
    public static decimal LineDuty(long lineAmount, int vatRatePercent, decimal dutyPercent) =>
        lineAmount <= 0 || dutyPercent <= 0 ? 0 : lineAmount * 100m / (100 + vatRatePercent) * dutyPercent / 100m;

    public static long RoundDuty(decimal duty) =>
        Math.Min((long)Math.Ceiling(duty / 1000m) * 1000, IchigoPrinting.Areas.Admin.ViewModels.QuotePriceLimits.MaximumImportFee);

    public static string DutyNote(bool hasOriginCertificate) => hasOriginCertificate
        ? "ưu đãi VKFTA, có C/O mẫu VK"
        : "thuế suất MFN, chưa có C/O mẫu VK";

    private static long Read(IConfiguration? configuration, string key, long fallback) =>
        long.TryParse(configuration?[key], out var value) && value > 0 ? value : fallback;
}

/// <summary>The lines a quote shows for the international part, shared by the order pages and emails.</summary>
public static class QuoteImportLines
{
    public static IReadOnlyList<(string Label, long Amount)> For(long importFee, long shipping, long duty, string? dutyNote)
    {
        if (importFee <= 0) return [];
        // Quotes made before GD7-04 have no breakdown.
        if (shipping + duty != importFee) return [("Vận chuyển quốc tế và thông quan", importFee)];
        return
        [
            ("Cước vận chuyển Hàn Quốc → Việt Nam", shipping),
            ($"Thuế nhập khẩu{(string.IsNullOrWhiteSpace(dutyNote) ? "" : $" ({dutyNote})")}", duty)
        ];
    }

    public static IReadOnlyList<(string Label, long Amount)> For(IchigoPrinting.Models.Quote quote) =>
        For(quote.ImportFeeAmount, quote.InternationalShippingAmount, quote.ImportDutyAmount, quote.ImportDutyNote);
}

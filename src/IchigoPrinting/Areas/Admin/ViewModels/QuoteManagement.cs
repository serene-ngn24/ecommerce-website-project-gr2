using System.ComponentModel.DataAnnotations;
using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed record AdminQuoteOrderRow(
    int OrderId, string OrderCode, string CustomerName, OrderStatus Status,
    int? LatestQuoteVersion, QuoteStatus? LatestQuoteStatus, DateTime CreatedAt);

public sealed record QuoteEditorLine(
    int OrderItemId, int RevisionId, string ProductName, string Size, string Material,
    int Quantity, long ReferenceUnitPrice, long? CurrentUnitPrice)
{
    public string? HsCode { get; init; }
    public decimal MfnDutyPercent { get; init; }
    public decimal VkftaDutyPercent { get; init; }
    public int GramsPerUnit { get; init; }
}

public sealed record QuoteEditorData(
    int OrderId, string OrderCode, OrderStatus Status, string RecipientName,
    string PhoneNumber, string ProvinceOrCity, string Ward, string AddressLine,
    string? ShippingRegionCodeSnapshot, long? ShippingFeeAmountSnapshot,
    int? CurrentQuoteId, int? CurrentVersion, string? CurrentVoucherCode,
    IReadOnlyList<QuoteEditorLine> Lines, DeliveryMethod DeliveryMethod = IchigoPrinting.Models.DeliveryMethod.HomeDelivery,
    long? ShippingFeeOriginal = null, bool ShippingFeeIsEstimate = false)
{
    public long? CurrentShipping { get; init; }
    public long? CurrentDuty { get; init; }
    public bool CurrentHasOrigin { get; init; } = true;
    public long WeightGrams { get; init; }
    public long RatePerKg { get; init; }
    public long SuggestedShipping { get; init; }
    public long SuggestedDutyWithOrigin { get; init; }
    public long SuggestedDutyWithoutOrigin { get; init; }
    public int VatRatePercent { get; init; }
}

public sealed class QuoteSaveForm
{
    public int? ExpectedQuoteId { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    // GD7-04: Korea to Vietnam air freight for this order, suggested from the estimated weight.
    [Range(0, QuotePriceLimits.MaximumImportFee,
        ErrorMessage = "Cước vận chuyển quốc tế phải từ 0 ₫ đến 50.000.000 ₫.")]
    public long InternationalShippingAmount { get; set; }

    // Import duty for this order: VKFTA rate with a C/O form VK, MFN rate without it.
    [Range(0, QuotePriceLimits.MaximumImportFee,
        ErrorMessage = "Thuế nhập khẩu phải từ 0 ₫ đến 50.000.000 ₫.")]
    public long ImportDutyAmount { get; set; }

    public bool HasOriginCertificate { get; set; } = true;

    // Total of the international part, kept on the quote as ImportFeeAmount.
    public long ImportFeeAmount => InternationalShippingAmount + ImportDutyAmount;

    public List<QuoteSaveLine> Lines { get; set; } = [];
}

public sealed class QuoteSaveLine
{
    public int OrderItemId { get; set; }

    // A printed item is never free, and the cap keeps line totals far from overflow.
    [Range(QuotePriceLimits.MinimumUnitPrice, QuotePriceLimits.MaximumUnitPrice,
        ErrorMessage = "Đơn giá phải từ 1.000 ₫ đến 100.000.000 ₫.")]
    public long UnitPrice { get; set; }
}

public sealed record QuoteSavePage(QuoteEditorData Editor, QuoteSaveForm Form, bool IsFirstQuote);

public static class QuotePriceLimits
{
    public const long MinimumUnitPrice = 1_000;
    public const long MaximumUnitPrice = 100_000_000;
    public const long MaximumImportFee = 50_000_000;
}

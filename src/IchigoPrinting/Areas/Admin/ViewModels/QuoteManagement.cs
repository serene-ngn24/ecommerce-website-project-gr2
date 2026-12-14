using System.ComponentModel.DataAnnotations;
using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed record AdminQuoteOrderRow(
    int OrderId, string OrderCode, string CustomerName, OrderStatus Status,
    int? LatestQuoteVersion, QuoteStatus? LatestQuoteStatus, DateTime CreatedAt);

public sealed record QuoteEditorLine(
    int OrderItemId, int RevisionId, string ProductName, string Size, string Material,
    int Quantity, long ReferenceUnitPrice, long? CurrentUnitPrice);

public sealed record QuoteEditorData(
    int OrderId, string OrderCode, OrderStatus Status, string RecipientName,
    string PhoneNumber, string ProvinceOrCity, string Ward, string AddressLine,
    string? ShippingRegionCodeSnapshot, long? ShippingFeeAmountSnapshot,
    int? CurrentQuoteId, int? CurrentVersion, string? CurrentVoucherCode,
    IReadOnlyList<QuoteEditorLine> Lines);

public sealed class QuoteSaveForm
{
    public int? ExpectedQuoteId { get; set; }

    [Required, StringLength(200)]
    public string RecipientName { get; set; } = "";

    [Required, StringLength(32)]
    public string PhoneNumber { get; set; } = "";

    [Required, StringLength(200)]
    public string ProvinceOrCity { get; set; } = "";

    [StringLength(200)]
    public string Ward { get; set; } = "";

    [Required, StringLength(500)]
    public string AddressLine { get; set; } = "";

    [StringLength(500)]
    public string? Note { get; set; }

    public List<QuoteSaveLine> Lines { get; set; } = [];
}

public sealed class QuoteSaveLine
{
    public int OrderItemId { get; set; }

    [Range(0, long.MaxValue)]
    public long UnitPrice { get; set; }
}

public sealed record QuoteSavePage(QuoteEditorData Editor, QuoteSaveForm Form, bool IsFirstQuote);

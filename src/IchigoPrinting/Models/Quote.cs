using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Models;

public class Quote
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int VersionNumber { get; set; }
    public QuoteStatus Status { get; set; }
    public long Subtotal { get; set; }
    public long DiscountAmount { get; set; }
    public required string ShippingRegionCodeSnapshot { get; set; }
    public long ShippingFeeAmount { get; set; }
    // Free shipping support already taken off ShippingFeeAmount, kept for display.
    public long ShippingSupportAmount { get; set; }
    // Korea to Vietnam freight, import duty and customs clearance shared to this order (GD7-03).
    public long ImportFeeAmount { get; set; }
    // Breakdown of ImportFeeAmount (GD7-04): air freight by estimated weight and import duty by HS code.
    // Quotes made before GD7-04 keep both at 0 and show ImportFeeAmount as one line.
    public long InternationalShippingAmount { get; set; }
    public long ImportDutyAmount { get; set; }
    [MaxLength(200)]
    public string? ImportDutyNote { get; set; }
    // VAT rate in force when the quote was made; prices are VAT-inclusive, the VAT amount is derived from it.
    public int VatRatePercent { get; set; }
    public string? RecipientNameSnapshot { get; set; }
    public string? PhoneNumberSnapshot { get; set; }
    public string? ProvinceOrCitySnapshot { get; set; }
    public string? WardSnapshot { get; set; }
    public string? AddressLineSnapshot { get; set; }
    public int? VoucherId { get; set; }
    public string? VoucherCodeSnapshot { get; set; }
    public long TotalAmount { get; set; }
    public required string CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? RejectedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? SupersededAt { get; set; }
    public string? Note { get; set; }
}

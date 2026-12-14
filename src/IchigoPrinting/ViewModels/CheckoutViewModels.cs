using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using IchigoPrinting.Models;
using IchigoPrinting.Services;

namespace IchigoPrinting.ViewModels;

public sealed class CheckoutInput : IValidatableObject
{
    [Required, StringLength(200)] public string RecipientName { get; set; } = "";
    [Required, StringLength(20)] public string PhoneNumber { get; set; } = "";
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = "";
    [StringLength(100)] public string? ProvinceOrCity { get; set; }
    [StringLength(100)] public string? Ward { get; set; }
    [StringLength(300)] public string? AddressLine { get; set; }
    public string? ShippingRegionCode { get; set; }
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.HomeDelivery;
    [StringLength(128)] public string? RequestedVoucherCode { get; set; }
    [StringLength(2000)] public string? CustomerNote { get; set; }
    [Required, StringLength(2048)] public string CheckoutToken { get; set; } = "";
    // GHN two-level address (province and ward ids from GHN master data). Used only when GHN shipping is configured.
    [Range(1, int.MaxValue)] public int? CarrierProvinceId { get; set; }
    [Range(1, int.MaxValue)] public int? CarrierWardId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var phone = PhoneNumber?.Trim() ?? "";
        if (!Regex.IsMatch(phone, @"^(?:0[0-9]{9,10}|\+84[0-9]{9,10})$"))
            yield return new ValidationResult("Số điện thoại phải bắt đầu bằng 0 hoặc +84 và có 10–11 chữ số.",
                [nameof(PhoneNumber)]);
        if (CarrierProvinceId is null || CarrierWardId is null)
            yield return new ValidationResult("Chọn tỉnh/thành phố và phường/xã nhận hàng.", [nameof(CarrierWardId)]);
        if (!Enum.IsDefined(DeliveryMethod))
            yield return new ValidationResult("Chọn cách nhận hàng.", [nameof(DeliveryMethod)]);
        if (DeliveryMethod == DeliveryMethod.HomeDelivery && string.IsNullOrWhiteSpace(AddressLine))
            yield return new ValidationResult("Nhập số nhà và tên đường.", [nameof(AddressLine)]);
        if (DeliveryMethod == DeliveryMethod.HomeDelivery && !string.IsNullOrWhiteSpace(AddressLine) &&
            !Regex.IsMatch(AddressLine.Trim(), @"^\d+[A-Za-z]?(?:/\d+[A-Za-z]?)*\s+\S+", RegexOptions.CultureInvariant))
            yield return new ValidationResult("Nhập số nhà và tên đường.", [nameof(AddressLine)]);
        if (RequestedVoucherCode?.Any(char.IsControl) == true)
            yield return new ValidationResult("Mã voucher chứa ký tự không hợp lệ.",
                [nameof(RequestedVoucherCode)]);
    }
}

public sealed record CheckoutPreview(CartPage Cart, string CheckoutToken, IReadOnlyList<string> Blockers);

public sealed record CheckoutPage(CheckoutInput Form, CheckoutPreview Preview)
{
    public IReadOnlyList<IchigoPrinting.Services.AvailableVoucher> Vouchers { get; init; } = [];
}

public sealed record CheckoutReceipt(int OrderId, string OrderCode, OrderStatus Status,
    DateTime CreatedAt, long? ShippingFee, IReadOnlyList<CheckoutReceiptLine> Items);

public sealed record CheckoutReceiptLine(string ProductName, string Size, string Material,
    int PrintSides, int Quantity, long ReferenceUnitPrice, string? ImagePath = null);

/// <summary>Delivery change form shared by the customer order page and the staff order page.</summary>
public sealed record DeliveryEditor(Order Order, string SaveUrl, string EstimateUrl, string Intro, bool FeeLocked = false,
    bool Open = false, string Prefix = "Shipping");

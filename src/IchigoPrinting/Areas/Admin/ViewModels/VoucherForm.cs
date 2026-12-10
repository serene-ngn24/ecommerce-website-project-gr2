using System.ComponentModel.DataAnnotations;
using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed class VoucherForm : IValidatableObject
{
    [Required(ErrorMessage = "Nhập mã voucher.")]
    public string Code { get; set; } = "";

    [Required(ErrorMessage = "Nhập tên chương trình.")]
    public string Name { get; set; } = "";

    public string? Description { get; set; }

    [EnumDataType(typeof(DiscountType), ErrorMessage = "Chọn loại giảm hợp lệ.")]
    public DiscountType DiscountType { get; set; } = DiscountType.FixedAmount;

    [Required(ErrorMessage = "Nhập mức giảm.")]
    [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "Mức giảm phải là số nguyên dương.")]
    public long? DiscountValue { get; set; }

    [Required(ErrorMessage = "Nhập tiền hàng tối thiểu.")]
    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "Tiền hàng tối thiểu phải là số nguyên không âm.")]
    public long? MinimumOrderAmount { get; set; } = 0;

    [Range(typeof(long), "1", "9223372036854775807", ErrorMessage = "Mức giảm tối đa phải là số nguyên dương.")]
    public long? MaximumDiscountAmount { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Giới hạn toàn hệ thống phải là số nguyên dương.")]
    public int? UsageLimit { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Giới hạn mỗi khách phải là số nguyên dương.")]
    public int? PerUserLimit { get; set; }

    [Required(ErrorMessage = "Nhập thời điểm bắt đầu.")]
    public DateTime? StartAt { get; set; }

    [Required(ErrorMessage = "Nhập thời điểm kết thúc.")]
    public DateTime? EndAt { get; set; }

    public bool IsPublic { get; set; }
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DiscountType == DiscountType.Percentage && DiscountValue > 100)
        {
            yield return new ValidationResult("Mức giảm phần trăm phải từ 1 đến 100.", [nameof(DiscountValue)]);
        }

        if (EndAt <= StartAt)
        {
            yield return new ValidationResult("Thời điểm kết thúc phải sau thời điểm bắt đầu.", [nameof(EndAt)]);
        }
    }
}

public sealed record VoucherEditor(int? Id, VoucherForm Form);

public sealed record AdminVoucherList(IReadOnlyList<Voucher> Vouchers, DateTime UtcNow,
    IReadOnlyDictionary<int, int> UsedCounts);

using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.ViewModels;

public sealed class AccountProfileViewModel
{
    [Required(ErrorMessage = "Nhập họ tên."), StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    public string FullName { get; set; } = "";

    [RegularExpression(@"^(0|\+84)\d{9}$", ErrorMessage = "Số điện thoại gồm 10 chữ số, bắt đầu bằng 0 hoặc +84.")]
    public string? PhoneNumber { get; set; }

    public string Email { get; set; } = "";
}

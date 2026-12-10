using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.ViewModels;

public sealed class AccountEmailViewModel
{
    public string CurrentEmail { get; set; } = "";

    [Required(ErrorMessage = "Nhập email mới."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(256)]
    public string NewEmail { get; set; } = "";

    [Required(ErrorMessage = "Nhập mật khẩu hiện tại để xác nhận."), DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace IchigoPrinting.Infrastructure;

// Gán thông báo tiếng Việt cho các thuộc tính kiểm tra dữ liệu chưa tự đặt ErrorMessage.
// Câu không chứa tên thuộc tính vì tên thuộc tính trong code là tiếng Anh.
public sealed class VietnameseValidationMetadataProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (!string.IsNullOrEmpty(attribute.ErrorMessage) || attribute.ErrorMessageResourceType is not null ||
                !string.IsNullOrEmpty(attribute.ErrorMessageResourceName)) continue;
            var message = attribute switch
            {
                RequiredAttribute => "Vui lòng nhập thông tin này.",
                StringLengthAttribute length when length.MinimumLength > 0 => "Cần từ {2} đến {1} ký tự.",
                StringLengthAttribute => "Tối đa {1} ký tự.",
                MaxLengthAttribute => "Tối đa {1} ký tự.",
                MinLengthAttribute => "Cần ít nhất {1} ký tự.",
                RangeAttribute => "Giá trị phải từ {1} đến {2}.",
                EmailAddressAttribute => "Email không hợp lệ.",
                PhoneAttribute => "Số điện thoại không hợp lệ.",
                CompareAttribute => "Thông tin nhập lại không khớp.",
                RegularExpressionAttribute => "Thông tin không đúng định dạng.",
                _ => null
            };
            if (message is not null) attribute.ErrorMessage = message;
        }
    }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace IchigoPrinting.ViewModels;

public sealed class CheckoutRequestViewModel
{
    [Required, StringLength(256)]
    public string ContactName { get; set; } = "";

    [Required, Phone, StringLength(32)]
    public string ContactPhone { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string ContactEmail { get; set; } = "";

    [Required, StringLength(256)]
    public string RecipientName { get; set; } = "";

    [Required, Phone, StringLength(32)]
    public string RecipientPhone { get; set; } = "";

    [Required, StringLength(120)]
    public string ProvinceOrCity { get; set; } = "";

    [Required, StringLength(120)]
    public string Ward { get; set; } = "";

    [Required, StringLength(500)]
    public string AddressLine { get; set; } = "";

    [StringLength(1000)]
    public string? CustomerNote { get; set; }

    [Required, StringLength(80)]
    public string CheckoutToken { get; set; } = Guid.NewGuid().ToString("N");

    public List<CheckoutRequestItem> Items { get; set; } = [];
}

public sealed class CheckoutRequestItem
{
    [Range(1, int.MaxValue)]
    public int CartItemId { get; set; }

    [Required, StringLength(80)]
    public string ConcurrencyToken { get; set; } = "";

    [Range(1, int.MaxValue)]
    public int ProductOptionId { get; set; }

    [Range(1, 100000)]
    public int Quantity { get; set; }

    public IFormFile? FrontFile { get; set; }
    public IFormFile? BackFile { get; set; }
}

public sealed record CheckoutSuccessViewModel(int OrderId, string OrderCode, DateTime CreatedAt);

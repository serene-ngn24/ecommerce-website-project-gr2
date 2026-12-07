using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Models;

public class ProductOption
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    [MaxLength(100)]
    public required string Size { get; set; }
    [MaxLength(100)]
    public required string Material { get; set; }
    public int PrintSides { get; set; }
    public long ReferencePrice { get; set; }
    public string? MockupFrontPath { get; set; }
    public string? MockupBackPath { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Product Product { get; set; } = null!;
    public ICollection<ProductOptionPromotion> Promotions { get; } = new List<ProductOptionPromotion>();
}

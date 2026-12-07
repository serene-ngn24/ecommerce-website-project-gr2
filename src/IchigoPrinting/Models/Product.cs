using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Models;

public class Product
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    [MaxLength(200)]
    public required string Name { get; set; }
    [MaxLength(220)]
    public required string Slug { get; set; }
    public required string Description { get; set; }
    public required string ImagePath { get; set; }
    public string? MockupFrontPath { get; set; }
    public string? MockupBackPath { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Category Category { get; set; } = null!;
    public ICollection<ProductOption> Options { get; } = new List<ProductOption>();
}

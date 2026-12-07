namespace IchigoPrinting.Models;

public class ProductReview
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsVisible { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public OrderItem OrderItem { get; set; } = null!;
}

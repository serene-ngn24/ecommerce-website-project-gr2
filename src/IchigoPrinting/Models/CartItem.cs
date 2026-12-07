namespace IchigoPrinting.Models;

public class CartItem
{
    public int Id { get; set; }
    public required string UserId { get; set; }
    public int ProductOptionId { get; set; }
    public int Quantity { get; set; }
    public string? CustomerNote { get; set; }
    public string ConcurrencyToken { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

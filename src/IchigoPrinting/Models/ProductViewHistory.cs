namespace IchigoPrinting.Models;

public class ProductViewHistory
{
    public required string UserId { get; set; }
    public int ProductId { get; set; }
    public DateTime LastViewedAt { get; set; }
}

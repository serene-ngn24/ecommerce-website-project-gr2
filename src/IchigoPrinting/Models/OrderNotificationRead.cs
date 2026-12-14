namespace IchigoPrinting.Models;

public sealed class OrderNotificationRead
{
    public required string UserId { get; init; }
    public int OrderStatusHistoryId { get; init; }
    public DateTime ReadAt { get; init; }
}

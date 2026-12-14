using IchigoPrinting.Models;

namespace IchigoPrinting.ViewModels;

public sealed class OrderNotification
{
    public int HistoryId { get; init; }
    public int OrderId { get; init; }
    public required string OrderCode { get; init; }
    public OrderStatus NewStatus { get; init; }
    public DateTime ChangedAt { get; init; }
    public bool IsRead { get; init; }
}

public sealed record OrderNotificationsPage(IReadOnlyList<OrderNotification> Items, int PageNumber, bool HasNextPage);

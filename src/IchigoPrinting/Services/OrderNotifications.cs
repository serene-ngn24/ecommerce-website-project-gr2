using IchigoPrinting.Data;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class OrderNotifications(AppDbContext db, TimeProvider clock)
{
    private const int PageSize = 20;
    public const int MaximumPageNumber = int.MaxValue / PageSize;

    private IQueryable<OrderNotification> ForCustomer(string userId) =>
        from order in db.Orders.AsNoTracking()
        join history in db.OrderStatusHistory.AsNoTracking() on order.Id equals history.OrderId
        where order.UserId == userId
            && (history.PreviousStatus == null || history.PreviousStatus != history.NewStatus)
        select new OrderNotification
        {
            HistoryId = history.Id, OrderId = order.Id, OrderCode = order.OrderCode,
            NewStatus = history.NewStatus, ChangedAt = history.ChangedAt,
            IsRead = db.OrderNotificationReads.Any(read => read.UserId == userId && read.OrderStatusHistoryId == history.Id)
        };

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct) =>
        ForCustomer(userId).CountAsync(item => !item.IsRead, ct);

    public async Task<OrderNotificationsPage> ListAsync(string userId, int pageNumber, CancellationToken ct)
    {
        var items = await ForCustomer(userId)
            .OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.HistoryId)
            .Skip((pageNumber - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);
        var hasNextPage = items.Count > PageSize;
        if (hasNextPage) items.RemoveAt(PageSize);
        return new OrderNotificationsPage(items, pageNumber, hasNextPage);
    }

    public async Task<bool> MarkReadAsync(string userId, int historyId, CancellationToken ct)
    {
        // Check ownership in the write statement and keep the original read time on retries.
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "OrderNotificationReads" ("UserId", "OrderStatusHistoryId", "ReadAt")
            SELECT {userId}, history."Id", {clock.GetUtcNow().UtcDateTime}
            FROM "OrderStatusHistory" AS history
            JOIN "Orders" AS orders ON orders."Id" = history."OrderId"
            WHERE history."Id" = {historyId} AND orders."UserId" = {userId}
                AND (history."PreviousStatus" IS NULL OR history."PreviousStatus" <> history."NewStatus")
            ON CONFLICT ("UserId", "OrderStatusHistoryId") DO NOTHING
            """, ct);

        return inserted != 0 || await ForCustomer(userId).AnyAsync(item => item.HistoryId == historyId, ct);
    }
}

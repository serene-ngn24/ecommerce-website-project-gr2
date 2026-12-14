using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed record AccountProduct(string Slug, string Name, string ImagePath, string Category);

public sealed record AccountLatestOrder(int Id, string OrderCode, OrderStatus Status, DateTime CreatedAt,
    string? FirstItemName, string? FirstItemImage, int ItemCount, long? QuoteTotal);

public sealed record AccountOverview(string DisplayName, int OrderCount, AccountLatestOrder? LatestOrder,
    IReadOnlyList<AccountProduct> RecentlyViewed, IReadOnlyList<AccountProduct> Purchased);

// GD5-15: data for the customer account page. Every query is scoped to the signed-in user's id.
public sealed class CustomerAccount(AppDbContext db)
{
    private const int ProductLimit = 4;

    private static readonly OrderStatus[] PurchasedStatuses =
        [OrderStatus.Paid, OrderStatus.Batched, OrderStatus.InProduction, OrderStatus.InTransitToVietnam,
         OrderStatus.ArrivedAtWarehouse, OrderStatus.ReadyForPickup, OrderStatus.Shipping, OrderStatus.Completed];

    public async Task<AccountOverview> GetOverviewAsync(string userId, string displayName, CancellationToken ct)
    {
        var orders = db.Orders.AsNoTracking().Where(order => order.UserId == userId);
        var orderCount = await orders.CountAsync(ct);

        var latest = await orders.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Select(order => new
            {
                order.Id, order.OrderCode, order.Status, order.CreatedAt,
                ItemCount = order.Items.Count,
                FirstItem = order.Items.OrderBy(item => item.Id)
                    .Select(item => new { item.Product.Name, item.Product.ImagePath }).FirstOrDefault(),
                QuoteTotal = db.Quotes.Where(quote => quote.OrderId == order.Id &&
                        (quote.Status == QuoteStatus.Sent || quote.Status == QuoteStatus.Accepted))
                    .OrderByDescending(quote => quote.VersionNumber)
                    .Select(quote => (long?)quote.TotalAmount).FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        var recentlyViewed = await (from view in db.ProductViewHistory.AsNoTracking()
                                    join product in db.Products.AsNoTracking() on view.ProductId equals product.Id
                                    where view.UserId == userId && product.IsActive && product.Category.IsActive
                                    orderby view.LastViewedAt descending
                                    select new AccountProduct(product.Slug, product.Name, product.ImagePath, product.Category.Name))
            .Take(ProductLimit).ToListAsync(ct);

        var purchasedRows = await db.OrderItems.AsNoTracking()
            .Where(item => item.Order.UserId == userId && PurchasedStatuses.Contains(item.Order.Status))
            .Select(item => new
            {
                item.ProductId, item.Order.CreatedAt, item.Product.Slug, item.Product.Name, item.Product.ImagePath,
                Category = item.Product.Category.Name, Visible = item.Product.IsActive && item.Product.Category.IsActive
            })
            .ToListAsync(ct);
        var purchased = purchasedRows.Where(row => row.Visible)
            .GroupBy(row => row.ProductId)
            .Select(group => group.OrderByDescending(row => row.CreatedAt).First())
            .OrderByDescending(row => row.CreatedAt)
            .Take(ProductLimit)
            .Select(row => new AccountProduct(row.Slug, row.Name, row.ImagePath, row.Category))
            .ToList();

        return new AccountOverview(displayName, orderCount,
            latest is null ? null : new AccountLatestOrder(latest.Id, latest.OrderCode, latest.Status, latest.CreatedAt,
                latest.FirstItem?.Name, latest.FirstItem?.ImagePath, latest.ItemCount, latest.QuoteTotal),
            recentlyViewed, purchased);
    }

    public async Task RecordViewAsync(string userId, int productId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var updated = await db.ProductViewHistory
            .Where(view => view.UserId == userId && view.ProductId == productId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(view => view.LastViewedAt, now), ct);
        if (updated > 0) return;

        var entry = db.ProductViewHistory.Add(new ProductViewHistory { UserId = userId, ProductId = productId, LastViewedAt = now });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request for the same user and product inserted the row first; the timestamp is close enough.
            entry.State = EntityState.Detached;
        }
    }
}

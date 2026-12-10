using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class CustomerCart(AppDbContext db, TimeProvider clock)
{
    public Task<List<CartItem>> ListAsync(string userId, CancellationToken ct) => db.CartItems.AsNoTracking()
        .Where(item => item.UserId == userId)
        .OrderBy(item => item.CreatedAt)
        .ThenBy(item => item.Id)
        .ToListAsync(ct);

    public async Task<CartMutationResult> AddAsync(string userId, int productOptionId, int quantity, CancellationToken ct)
    {
        if (productOptionId <= 0 || quantity is < 1 or > 100000) return CartMutationResult.Invalid;
        var active = await db.ProductOptions.AnyAsync(option => option.Id == productOptionId && option.IsActive &&
            option.Product.IsActive && option.Product.Category.IsActive, ct);
        if (!active) return CartMutationResult.NotAvailable;

        var now = clock.GetUtcNow().UtcDateTime;
        var item = await db.CartItems.FirstOrDefaultAsync(row => row.UserId == userId && row.ProductOptionId == productOptionId, ct);
        if (item is null)
        {
            item = new CartItem
            {
                UserId = userId,
                ProductOptionId = productOptionId,
                Quantity = quantity,
                CreatedAt = now
            };
            db.CartItems.Add(item);
        }
        else
        {
            if (item.Quantity > 100000 - quantity) return CartMutationResult.Invalid;
            item.Quantity += quantity;
            item.UpdatedAt = now;
            item.ConcurrencyToken = Guid.NewGuid().ToString("N");
        }

        try
        {
            await db.SaveChangesAsync(ct);
            return CartMutationResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return CartMutationResult.Conflict;
        }
    }

    public async Task<CartMutationResult> SetQuantityAsync(string userId, int cartItemId, int quantity,
        string concurrencyToken, CancellationToken ct)
    {
        if (cartItemId <= 0 || quantity is < 0 or > 100000 || string.IsNullOrWhiteSpace(concurrencyToken))
            return CartMutationResult.Invalid;
        var item = await db.CartItems.SingleOrDefaultAsync(row => row.Id == cartItemId && row.UserId == userId, ct);
        if (item is null) return CartMutationResult.NotFound;
        if (!string.Equals(item.ConcurrencyToken, concurrencyToken, StringComparison.Ordinal))
            return CartMutationResult.Conflict;

        if (quantity == 0) db.CartItems.Remove(item);
        else
        {
            item.Quantity = quantity;
            item.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            item.ConcurrencyToken = Guid.NewGuid().ToString("N");
        }

        try
        {
            await db.SaveChangesAsync(ct);
            return CartMutationResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return CartMutationResult.Conflict;
        }
    }
}

public enum CartMutationResult { Success, Invalid, NotAvailable, NotFound, Conflict }

using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductCatalog(AppDbContext db)
{
    public Task<List<ProductCard>> GetFeaturedAsync(CancellationToken cancellationToken) =>
        LoadCardsAsync(AvailableProducts.Where(product => product.IsFeatured), cancellationToken);

    public async Task<ProductList> GetListAsync(string? category, CancellationToken cancellationToken)
    {
        category = string.IsNullOrWhiteSpace(category) ? null : category.Trim().ToLowerInvariant();
        var categories = await db.Categories.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CategoryChoice(item.Slug, item.Name))
            .ToListAsync(cancellationToken);

        var query = AvailableProducts;
        if (category is not null)
        {
            query = query.Where(product => product.Category.Slug == category);
        }

        return new ProductList(await LoadCardsAsync(query, cancellationToken), categories, category);
    }

    private IQueryable<Product> AvailableProducts => db.Products.AsNoTracking()
        .Where(product => product.IsActive && product.Category.IsActive && product.Options.Any(option => option.IsActive));

    private static async Task<List<ProductCard>> LoadCardsAsync(IQueryable<Product> query, CancellationToken cancellationToken)
    {
        var cards = await query.OrderBy(product => product.Id)
            .Select(product => new ProductCard(product.Slug, product.Name, product.ImagePath,
                product.Options.Where(option => option.IsActive).Min(option => option.ReferencePrice),
                product.Options.Where(option => option.IsActive).Max(option => option.ReferencePrice)))
            .ToListAsync(cancellationToken);

        // Reference links are available while GD5-03 builds the MVC product detail page.
        return cards.Select(card => card with { PrototypeProductId = DemoData.GetPrototypeProductId(card.Slug) }).ToList();
    }
}

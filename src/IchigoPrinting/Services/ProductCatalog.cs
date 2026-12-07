using System.Text.RegularExpressions;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductCatalog(AppDbContext db)
{
    public Task<List<ProductCard>> GetFeaturedAsync(CancellationToken cancellationToken) =>
        LoadCardsAsync(AvailableProducts.Where(product => product.IsFeatured), null, cancellationToken);

    public async Task<ProductList> GetListAsync(ProductFilters filters, bool isValid, CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CategoryChoice(item.Slug, item.Name))
            .ToListAsync(cancellationToken);
        var options = db.ProductOptions.AsNoTracking()
            .Where(option => option.IsActive && option.Product.IsActive && option.Product.Category.IsActive);
        var sizes = await options.Select(option => option.Size).Distinct().Order().ToListAsync(cancellationToken);
        var materials = await options.Select(option => option.Material).Distinct().Order().ToListAsync(cancellationToken);
        var available = AvailableProducts;
        var total = isValid ? await available.CountAsync(cancellationToken) : 0;
        var products = isValid ? await LoadCardsAsync(ApplyFilters(available, filters), filters.Sort, cancellationToken) : [];

        return new ProductList(products, categories, sizes, materials, filters, total);
    }

    private static IQueryable<Product> ApplyFilters(IQueryable<Product> query, ProductFilters filters)
    {
        var keyword = filters.Keyword?.Trim();
        if (!string.IsNullOrEmpty(keyword))
        {
            // EF Core SQLite translates Regex.IsMatch to REGEXP. Escape the term for a literal, Unicode-aware match.
            var pattern = "(?i)" + Regex.Escape(keyword);
            query = query.Where(product => Regex.IsMatch(product.Name, pattern));
        }

        var category = filters.CategorySlug;
        if (category is not null)
        {
            query = query.Where(product => product.Category.Slug == category);
        }

        var minimum = filters.MinimumReferencePrice;
        var maximum = filters.MaximumReferencePrice;
        var size = string.IsNullOrWhiteSpace(filters.Size) ? null : filters.Size.Trim();
        var material = string.IsNullOrWhiteSpace(filters.Material) ? null : filters.Material.Trim();
        int? sides = filters.PrintSides switch { "1" => 1, "2" => 2, _ => null };
        if (minimum is not null || maximum is not null || size is not null || material is not null || sides is not null)
        {
            query = query.Where(product => product.Options.Any(option => option.IsActive
                && (minimum == null || option.ReferencePrice >= minimum)
                && (maximum == null || option.ReferencePrice <= maximum)
                && (size == null || option.Size == size)
                && (material == null || option.Material == material)
                && (sides == null || option.PrintSides == sides)));
        }

        return query;
    }

    private IQueryable<Product> AvailableProducts => db.Products.AsNoTracking()
        .Where(product => product.IsActive && product.Category.IsActive && product.Options.Any(option => option.IsActive));

    private static async Task<List<ProductCard>> LoadCardsAsync(IQueryable<Product> query, string? sort,
        CancellationToken cancellationToken)
    {
        var projection = query.Select(product => new
        {
            product.Id, product.Slug, product.Name, product.ImagePath,
            Minimum = product.Options.Where(option => option.IsActive).Min(option => option.ReferencePrice),
            Maximum = product.Options.Where(option => option.IsActive).Max(option => option.ReferencePrice)
        });
        var ordered = sort switch
        {
            "asc" => projection.OrderBy(product => product.Minimum).ThenBy(product => product.Id),
            "desc" => projection.OrderByDescending(product => product.Minimum).ThenBy(product => product.Id),
            _ => projection.OrderBy(product => product.Id)
        };
        var cards = await ordered
            .Select(product => new ProductCard(product.Slug, product.Name, product.ImagePath, product.Minimum, product.Maximum))
            .ToListAsync(cancellationToken);

        // Reference links are available while GD5-03 builds the MVC product detail page.
        return cards.Select(card => card with { PrototypeProductId = DemoData.GetPrototypeProductId(card.Slug) }).ToList();
    }
}

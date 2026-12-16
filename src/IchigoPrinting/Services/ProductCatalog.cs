using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductCatalog(AppDbContext db)
{
    public Task<List<ProductCard>> GetFeaturedAsync(CancellationToken cancellationToken) =>
        LoadCardsAsync(AvailableProducts.Where(product => product.IsFeatured), PricedOptions(DateTime.UtcNow),
            null, cancellationToken);

    public Task<List<ProductOptionPrice>> GetOptionPricesAsync(int productId, CancellationToken cancellationToken) =>
        PricedOptions(DateTime.UtcNow)
            .Where(option => option.ProductId == productId)
            .OrderBy(option => option.ProductOptionId)
            .ToListAsync(cancellationToken);

    public Task<bool> HasCategoryAsync(string slug, CancellationToken ct) =>
        AvailableProducts.AnyAsync(product => product.Category.Slug == slug, ct);

    public async Task<ProductDetails?> GetDetailsAsync(string slug, CancellationToken ct)
    {
        var product = await AvailableProducts.Where(item => item.Slug == slug)
            .Select(item => new { item.Id, item.Slug, item.Name, item.Description, item.ImagePath,
                Category = new CategoryChoice(item.Category.Slug, item.Category.Name) })
            .SingleOrDefaultAsync(ct);
        if (product is null) return null;
        var options = await GetOptionPricesAsync(product.Id, ct);
        return options.Count == 0 ? null : new(product.Id, product.Slug, product.Name, product.Description, product.ImagePath,
            product.Category, SummarizePrice(options), options, DemoData.GetPrototypeProductId(product.Slug));
    }

    public async Task<ProductReviewsViewModel> GetProductReviewsAsync(
        int productId,
        CancellationToken ct)
    {
        var reviews = await (
            from review in db.ProductReviews.AsNoTracking()
            join order in db.Orders.AsNoTracking()
                on review.OrderId equals order.Id
            join user in db.Users.AsNoTracking()
                on order.UserId equals user.Id
            where review.IsVisible
                && order.Items.Any(item => item.ProductId == productId)
            orderby review.CreatedAt descending
            select new
            {
                review.OrderId,
                CustomerName = user.FullName,
                review.Rating,
                review.Comment,
                review.CreatedAt
            }
        ).ToListAsync(ct);

        var orderIds = reviews.Select(review => review.OrderId).Distinct().ToArray();

        var purchasedProducts = await db.OrderItems.AsNoTracking()
            .Where(item => orderIds.Contains(item.OrderId))
            .Select(item => new
            {
                item.OrderId,
                ProductName = item.Product.Name
            })
            .Distinct()
            .ToListAsync(ct);

        var result = reviews.Select(review => new PublicProductReview(
            string.IsNullOrWhiteSpace(review.CustomerName)
                ? "Khách hàng"
                : review.CustomerName,
            review.Rating,
            review.Comment,
            review.CreatedAt,
            purchasedProducts
                .Where(item => item.OrderId == review.OrderId)
                .Select(item => item.ProductName)
                .Distinct()
                .ToList()
        )).ToList();

        return new ProductReviewsViewModel(result);
    }

    public Task<List<ProductCard>> GetRelatedAsync(ProductDetails product, CancellationToken ct)
    {
        // Same category first; when the category is small, other products fill the row so it never shows one lonely card.
        var now = DateTime.UtcNow;
        var priced = PricedOptions(now);
        var relatedProducts = AvailableProducts
            .Where(item => item.Id != product.Id && priced.Any(option => option.ProductId == item.Id))
            .OrderBy(item => item.Category.Slug == product.Category.Slug ? 0 : 1)
            .ThenBy(item => item.Id)
            .Take(4);
        return LoadCardsAsync(relatedProducts, priced, null, ct);
    }

    public async Task<CartCatalog> GetCartAsync(int[] optionIds, int[] legacyIds, CancellationToken ct)
    {
        var options = await (from option in PricedOptions(DateTime.UtcNow)
                             join product in AvailableProducts on option.ProductId equals product.Id
                             where optionIds.Contains(option.ProductOptionId)
                             select new CartOption(option.ProductOptionId, product.Slug, product.Name, product.ImagePath,
                                 option.Size, option.Material, option.PrintSides, option.CurrentPrice)).ToListAsync(ct);
        var legacySlugs = legacyIds.Select(DemoData.GetPrototypeProductSlug).OfType<string>().Distinct().ToArray();
        var products = await AvailableProducts.Where(product => legacySlugs.Contains(product.Slug))
            .Select(product => new { product.Slug, product.Name, product.ImagePath }).ToListAsync(ct);
        return new(options, products.Select(product => new CartLegacyProduct(
            DemoData.GetPrototypeProductId(product.Slug)!.Value, product.Slug, product.Name, product.ImagePath)).ToList());
    }

    public async Task<ProductList> GetListAsync(ProductFilters filters, bool isValid, CancellationToken cancellationToken)
    {
        var pricedOptions = PricedOptions(DateTime.UtcNow);
        var categories = await db.Categories.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CategoryChoice(item.Slug, item.Name))
            .ToListAsync(cancellationToken);
        var options = AvailableOptions;
        var sizes = await options.Select(option => option.Size).Distinct().Order().ToListAsync(cancellationToken);
        var materials = await options.Select(option => option.Material).Distinct().Order().ToListAsync(cancellationToken);
       var available = AvailableProducts;
        var total = isValid ? await available.CountAsync(cancellationToken) : 0;

        if (isValid && !string.IsNullOrWhiteSpace(filters.Keyword))
        {
            var terms = SearchText.Normalize(filters.Keyword)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (terms.Length == 0)
            {
                available = available.Where(product => false);
            }
            else
            {
                var candidates = await available
        .Select(product => new
                    {
                        product.Id,
                        product.Name,
                        CategoryName = product.Category.Name,
                        CategorySlug = product.Category.Slug
                    })
                    .ToListAsync(cancellationToken);

                var matchingIds = candidates
                    .Where(product =>
                    {
                        var searchableText = SearchText.Normalize(
                            $"{product.Name} {product.CategoryName} {product.CategorySlug}");

                        return terms.All(term =>
                            searchableText.Contains(term, StringComparison.Ordinal));
                    })
                    .Select(product => product.Id)
                    .ToArray();

            available = available.Where(product => matchingIds.Contains(product.Id));
            }
        }

        var products = isValid
            ? await LoadCardsAsync(ApplyFilters(available, pricedOptions, filters), pricedOptions, filters.Sort, cancellationToken)
            : [];

        return new ProductList(products, categories, sizes, materials, filters, total);
    }

    private static IQueryable<Product> ApplyFilters(IQueryable<Product> query, IQueryable<ProductOptionPrice> pricedOptions,
        ProductFilters filters)
    {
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
            query = query.Where(product => pricedOptions.Any(option => option.ProductId == product.Id
                && (minimum == null || option.CurrentPrice >= minimum)
                && (maximum == null || option.CurrentPrice <= maximum)
                && (size == null || option.Size == size)
                && (material == null || option.Material == material)
                && (sides == null || option.PrintSides == sides)));
        }

        return query;
    }

    private IQueryable<Product> AvailableProducts => db.Products.AsNoTracking()
        .Where(product => product.IsActive && product.Category.IsActive && product.Options.Any(option => option.IsActive));

    private IQueryable<ProductOption> AvailableOptions => db.ProductOptions.AsNoTracking()
        .Where(option => option.IsActive && option.Product.IsActive && option.Product.Category.IsActive);

    private IQueryable<ProductOptionPrice> PricedOptions(DateTime now) => AvailableOptions
        .Select(option => new
        {
            Option = option,
            PromotionPrice = option.Promotions
                .Where(promotion => promotion.StartsAtUtc <= now && now < promotion.EndsAtUtc)
                .Select(promotion => (long?)promotion.PromotionPrice)
                .FirstOrDefault()
        })
        .Select(row => new ProductOptionPrice
        {
            ProductId = row.Option.ProductId,
            ProductOptionId = row.Option.Id,
            Size = row.Option.Size,
            Material = row.Option.Material,
            PrintSides = row.Option.PrintSides,
            ReferencePrice = row.Option.ReferencePrice,
            PromotionPrice = row.PromotionPrice,
            CurrentPrice = row.PromotionPrice ?? row.Option.ReferencePrice
        });

    private static async Task<List<ProductCard>> LoadCardsAsync(IQueryable<Product> query,
        IQueryable<ProductOptionPrice> pricedOptions, string? sort, CancellationToken cancellationToken)
    {
        var rows = from product in query
                   join option in pricedOptions on product.Id equals option.ProductId
                   select new { product.Id, product.Slug, product.Name, product.ImagePath, Category = product.Category.Name, Option = option };
        var ordered = (sort switch
        {
            "asc" => rows.OrderBy(row => pricedOptions.Where(option => option.ProductId == row.Id).Min(option => option.CurrentPrice)),
            "desc" => rows.OrderByDescending(row => pricedOptions.Where(option => option.ProductId == row.Id).Min(option => option.CurrentPrice)),
            _ => rows.OrderBy(row => row.Id)
        }).ThenBy(row => row.Id);
        var result = await ordered.ToListAsync(cancellationToken);

        return result.GroupBy(row => new { row.Id, row.Slug, row.Name, row.ImagePath, row.Category })
            .Select(product =>
            {
                var options = product.Select(row => row.Option).ToList();
                return new ProductCard(product.Key.Id, product.Key.Slug, product.Key.Name, product.Key.ImagePath,
                    SummarizePrice(options), options, product.Key.Category);
            }).ToList();
    }

    private static CatalogPrice SummarizePrice(IReadOnlyList<ProductOptionPrice> options)
    {
        var current = new PriceRange(options.Min(option => option.CurrentPrice), options.Max(option => option.CurrentPrice));
        var first = options[0];
        // Cross-multiply the price ratios so percentages that only round to the same display value stay distinct.
        if (first.PromotionPrice is long promotionPrice && options.All(option =>
            option.PromotionPrice is long price && (Int128)price * first.ReferencePrice == (Int128)promotionPrice * option.ReferencePrice))
        {
            var original = new PriceRange(options.Min(option => option.ReferencePrice), options.Max(option => option.ReferencePrice));
            return new CatalogPrice(current, original, first.DiscountPercent);
        }

        return new CatalogPrice(current);
    }
}

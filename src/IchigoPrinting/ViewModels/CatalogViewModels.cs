using IchigoPrinting.Services;

namespace IchigoPrinting.ViewModels;

public sealed record ProductCard(int Id, string Slug, string Name, string ImagePath, CatalogPrice Price,
    IReadOnlyList<ProductOptionPrice> Options, string? Category = null);

public sealed record PriceRange(long Minimum, long Maximum);

public sealed record CatalogPrice(PriceRange Current, PriceRange? Original = null, decimal? DiscountPercent = null);

public sealed class ProductOptionPrice
{
    public int ProductId { get; init; }
    public int ProductOptionId { get; init; }
    public required string Size { get; init; }
    public required string Material { get; init; }
    public int PrintSides { get; init; }
    public long ReferencePrice { get; init; }
    public long? PromotionPrice { get; init; }
    public long CurrentPrice { get; init; }

    public decimal? DiscountPercent => PromotionPrice is long price
        ? (ReferencePrice - price) * 100m / ReferencePrice
        : null;

    public CatalogPrice DisplayPrice => new(new PriceRange(CurrentPrice, CurrentPrice),
        PromotionPrice is not null ? new PriceRange(ReferencePrice, ReferencePrice) : null, DiscountPercent);
}

public sealed record CategoryChoice(string Slug, string Name);

public sealed record ProductList(IReadOnlyList<ProductCard> Products, IReadOnlyList<CategoryChoice> Categories,
    IReadOnlyList<string> Sizes, IReadOnlyList<string> Materials, ProductFilters Filters, int TotalProducts);

public sealed record HomePage(IReadOnlyList<ProductCard> Products, IReadOnlyList<BlogPost> Articles,
    IchigoPrinting.Services.HomeHighlight? Highlight = null);
public sealed record ProductDetails(int Id, string Slug, string Name, string Description, string ImagePath, CategoryChoice Category,
    CatalogPrice Price, IReadOnlyList<ProductOptionPrice> Options, int? LegacyId);
public sealed record ProductComboSuggestion(int ProductOptionId, string Slug, string Name, string ImagePath,
    string Size, string Material, int PrintSides, long UnitPrice);

public sealed record ProductDetailsPage(ProductDetails Product, ProductOptionPrice? Selected,
    IReadOnlyList<ProductCard> RelatedProducts, IReadOnlyList<BlogPost> Articles,
    IReadOnlyList<ProductComboSuggestion> Combos,
    ProductReviewsViewModel Reviews);
public sealed record CartOption(int ProductOptionId, string Slug, string Name, string ImagePath, string Size, string Material, int PrintSides, long CurrentPrice);
public sealed record CartLegacyProduct(int ProductId, string Slug, string Name, string ImagePath);
public sealed record CartCatalog(IReadOnlyList<CartOption> Options, IReadOnlyList<CartLegacyProduct> LegacyProducts);

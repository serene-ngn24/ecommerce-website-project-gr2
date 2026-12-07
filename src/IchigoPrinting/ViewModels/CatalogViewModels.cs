namespace IchigoPrinting.ViewModels;

public sealed record ProductCard(string Slug, string Name, string ImagePath, CatalogPrice Price)
{
    public int? PrototypeProductId { get; init; }
}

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

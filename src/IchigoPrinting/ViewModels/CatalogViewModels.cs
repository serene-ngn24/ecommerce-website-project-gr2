namespace IchigoPrinting.ViewModels;

public sealed record ProductCard(string Slug, string Name, string ImagePath, long MinimumReferencePrice,
    long MaximumReferencePrice)
{
    public int? PrototypeProductId { get; init; }
}

public sealed record CategoryChoice(string Slug, string Name);

public sealed record ProductList(IReadOnlyList<ProductCard> Products, IReadOnlyList<CategoryChoice> Categories,
    IReadOnlyList<string> Sizes, IReadOnlyList<string> Materials, ProductFilters Filters, int TotalProducts);

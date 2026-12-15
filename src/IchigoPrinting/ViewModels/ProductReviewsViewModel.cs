namespace IchigoPrinting.ViewModels;

public sealed record PublicProductReview(
    string CustomerName,
    int Rating,
    string? Comment,
    DateTime CreatedAt,
    IReadOnlyList<string> PurchasedProducts);

public sealed record ProductReviewsViewModel(IReadOnlyList<PublicProductReview> Reviews)
{
    public decimal? AverageRating => Reviews.Count == 0
        ? null
        : Reviews.Average(review => (decimal)review.Rating);
}
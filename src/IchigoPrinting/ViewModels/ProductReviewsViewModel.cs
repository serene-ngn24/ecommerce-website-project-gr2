namespace IchigoPrinting.ViewModels;

public sealed record PublicProductReview(int Rating, string? Comment, DateTime CreatedAt);

public sealed record ProductReviewsViewModel(IReadOnlyList<PublicProductReview> Reviews)
{
    public decimal? AverageRating => Reviews.Count == 0 ? null : Reviews.Average(review => (decimal)review.Rating);
}

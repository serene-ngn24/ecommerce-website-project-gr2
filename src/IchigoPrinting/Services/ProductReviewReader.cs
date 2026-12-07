using IchigoPrinting.Data;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductReviewReader(AppDbContext db)
{
    public async Task<ProductReviewsViewModel> ReadAsync(int productId, CancellationToken cancellationToken)
    {
        var reviews = await db.ProductReviews.AsNoTracking()
            .Where(review => review.IsVisible && review.OrderItem.ProductId == productId)
            .OrderByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id)
            .Select(review => new PublicProductReview(review.Rating, review.Comment, review.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ProductReviewsViewModel(reviews);
    }
}

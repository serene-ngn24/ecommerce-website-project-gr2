using System.Security.Claims;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductReviews(AppDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<ReviewSubmission> SubmitAsync(ClaimsPrincipal principal, int orderItemId, int rating,
        string? comment, CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(principal);
        if (principal.Identity?.IsAuthenticated != true || !principal.IsInRole("Customer") || string.IsNullOrEmpty(userId))
        {
            return ReviewSubmission.CustomerRequired;
        }

        if (rating is < 1 or > 5)
        {
            return ReviewSubmission.InvalidRating;
        }

        // SQLite serializes writes inside the transaction, while the unique OrderItemId index is the final guard.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var eligible = await db.OrderItems.AnyAsync(item => item.Id == orderItemId && item.Order.UserId == userId
            && item.Order.Status == OrderStatus.Completed && db.Users.Any(user => user.Id == userId && user.IsActive),
            cancellationToken);
        if (!eligible)
        {
            return ReviewSubmission.IneligibleOrderItem;
        }

        if (await db.ProductReviews.AnyAsync(review => review.OrderItemId == orderItemId, cancellationToken))
        {
            return ReviewSubmission.AlreadyReviewed;
        }

        db.ProductReviews.Add(new ProductReview
        {
            OrderItemId = orderItemId,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ReviewSubmission.Saved;
    }
}

public enum ReviewSubmission
{
    Saved,
    CustomerRequired,
    InvalidRating,
    IneligibleOrderItem,
    AlreadyReviewed
}

using System.Security.Claims;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class ProductReviews(AppDbContext db, UserManager<ApplicationUser> users)
{
    public async Task<ReviewSubmission> SubmitAsync(
        ClaimsPrincipal principal,
        int orderId,
        int rating,
        string? comment,
        CancellationToken cancellationToken)
    {
        var userId = users.GetUserId(principal);

        if (principal.Identity?.IsAuthenticated != true
            || !principal.IsInRole("Customer")
            || string.IsNullOrEmpty(userId))
        {
            return ReviewSubmission.CustomerRequired;
        }

        if (rating is < 1 or > 5)
        {
            return ReviewSubmission.InvalidRating;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var eligible = await db.Orders.AnyAsync(order =>
            order.Id == orderId
            && order.UserId == userId
            && order.Status == OrderStatus.Completed
            && db.Users.Any(user => user.Id == userId && user.IsActive),
            cancellationToken);

        if (!eligible)
        {
            return ReviewSubmission.IneligibleOrder;
        }

        if (await db.ProductReviews.AnyAsync(
            review => review.OrderId == orderId,
            cancellationToken))
        {
            return ReviewSubmission.AlreadyReviewed;
        }

        var review = new ProductReview
        {
            OrderId = orderId,
            Rating = rating,
            Comment = string.IsNullOrWhiteSpace(comment)
                ? null
                : comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        db.ProductReviews.Add(review);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.Entry(review).State = EntityState.Detached;

            if (await db.ProductReviews.AnyAsync(
                item => item.OrderId == orderId,
                cancellationToken))
            {
                return ReviewSubmission.AlreadyReviewed;
            }

            throw;
        }

        return ReviewSubmission.Saved;
    }
}

public enum ReviewSubmission
{
    Saved,
    CustomerRequired,
    InvalidRating,
    IneligibleOrder,
    AlreadyReviewed
}

using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

[Area("Customer"), Authorize(Roles = "Customer")]
public sealed class ProductReviewsController(ProductReviews reviews) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit([FromForm] int orderItemId, [FromForm] int rating, [FromForm] string? comment,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || orderItemId <= 0)
        {
            return BadRequest(new { code = "invalid_request", message = "Dữ liệu đánh giá không hợp lệ." });
        }

        var result = await reviews.SubmitAsync(User, orderItemId, rating, comment, cancellationToken);
        return result switch
        {
            ReviewSubmission.Saved => Ok(new { code = "saved", message = "Đã gửi đánh giá." }),
            ReviewSubmission.CustomerRequired => Forbid(),
            ReviewSubmission.InvalidRating => BadRequest(new { code = "invalid_rating", message = "Điểm đánh giá phải từ 1 đến 5." }),
            ReviewSubmission.IneligibleOrderItem => NotFound(new
            {
                code = "ineligible_order_item",
                message = "Dòng đơn hàng này chưa đủ điều kiện đánh giá."
            }),
            ReviewSubmission.AlreadyReviewed => Conflict(new
            {
                code = "already_reviewed",
                message = "Dòng đơn hàng này đã có đánh giá."
            }),
            _ => throw new InvalidOperationException("Unknown review submission result.")
        };
    }
}

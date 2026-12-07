using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.ViewComponents;

public sealed class ProductReviewsViewComponent(ProductReviewReader reviews) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int productId)
    {
        return View(await reviews.ReadAsync(productId, HttpContext.RequestAborted));
    }
}

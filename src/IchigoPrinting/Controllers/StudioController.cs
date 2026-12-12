using IchigoPrinting.Data;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Controllers;

// Trang Ichigo Studio: bộ sưu tập mẫu thiết kế. Mẫu và thông số in nằm ở wwwroot/data/design-templates.json,
// server chỉ cung cấp danh sách sản phẩm đang bán để trang chỉ dẫn tới sản phẩm còn đặt được.
public sealed class StudioController(AppDbContext db) : Controller
{
    [HttpGet("/Studio")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var products = await db.Products.AsNoTracking()
            .Where(product => product.IsActive && product.Category.IsActive && product.Options.Any(option => option.IsActive))
            .OrderBy(product => product.Name)
            .Select(product => new { product.Slug, product.Name })
            .ToListAsync(cancellationToken);
        var links = products
            .Select(product => new StudioProductLink(product.Slug, product.Name,
                Url.RouteUrl("ProductDetails", new { slug = product.Slug }) ?? $"/Products/{product.Slug}"))
            .ToList();
        return View(links);
    }
}

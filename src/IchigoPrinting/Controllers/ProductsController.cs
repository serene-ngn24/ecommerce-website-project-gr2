using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class ProductsController(ProductCatalog catalog, BlogPosts posts, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ProductFilters filters, CancellationToken cancellationToken)
    {
        if (Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment)) BlogPreview.Enable(this);
        return View(await catalog.GetListAsync(filters, ModelState.IsValid, cancellationToken));
    }

    [HttpGet("/Products/{slug}", Name = "ProductDetails")]
    public async Task<IActionResult> Details(string slug, int? productOptionId, CancellationToken ct)
    {
        var product = await catalog.GetDetailsAsync(slug, ct);
        if (product is null) return NotFound();
        var selected = productOptionId is int id
            ? product.Options.FirstOrDefault(item => item.ProductOptionId == id)
            : product.Options.Count == 1 ? product.Options[0] : null;
        if (!ModelState.IsValid || productOptionId.HasValue && selected is null) return NotFound();
        var preview = Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment);
        if (preview) BlogPreview.Enable(this);
        ViewData["ChatProductSlug"] = product.Slug;
        ViewData["ChatProductName"] = product.Name;
        var related = posts.List(preview).Where(post => post.CatalogLink?.Category == product.Category.Slug).Take(2).ToList();
        return View(new ProductDetailsPage(product, selected, related));
    }
}

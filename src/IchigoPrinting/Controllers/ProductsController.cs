using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class ProductsController(ProductCatalog catalog, CartService cart, BlogPosts posts, IWebHostEnvironment environment,
    CustomerAccount account) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ProductFilters filters, CancellationToken cancellationToken)
    {
        if (Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment)) BlogPreview.Enable(this);
        return View(await catalog.GetListAsync(filters, ModelState.IsValid, cancellationToken));
    }

    [HttpGet("/Products/{slug}", Name = "ProductDetails")]
    public async Task<IActionResult> Details(string slug, [FromQuery] int? productOptionId, CancellationToken ct)
    {
        if (!ModelState.IsValid ||
            (Request.Query.TryGetValue(nameof(productOptionId), out var optionIds) &&
                (optionIds.Count != 1 || productOptionId is null)))
            return NotFound();

        var product = await catalog.GetDetailsAsync(slug, ct);
        if (product is null) return NotFound();
        var reviews = await catalog.GetProductReviewsAsync(product.Id, ct);
        var selected = productOptionId is int id
            ? product.Options.FirstOrDefault(item => item.ProductOptionId == id)
            : product.Options.Count == 1 ? product.Options[0] : null;
        if (productOptionId.HasValue && selected is null) return NotFound();
        var preview = Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment);
        if (preview) BlogPreview.Enable(this);
        // GD5-15: remember the product for the signed-in customer's "Sản phẩm đã xem gần đây".
        if (User.IsInRole("Customer") &&
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value is { Length: > 0 } viewerId)
            await account.RecordViewAsync(viewerId, product.Id, ct);
        ViewData["ChatProductSlug"] = product.Slug;
        ViewData["ChatProductName"] = product.Name;
        var relatedProducts = await catalog.GetRelatedAsync(product, ct);
        var articles = (await posts.ListAsync(preview, ct))
            .Where(post => post.CatalogLink?.Category == product.Category.Slug)
            .Take(2)
            .ToList();
        var combos = await cart.GetProductComboSuggestionsAsync(product.Id, ct);
        return View(new ProductDetailsPage(
            product,
            selected,
            relatedProducts,
            articles,
            combos,
            reviews
        ));
    }
}

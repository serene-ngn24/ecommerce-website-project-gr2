using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class HomeController(ProductCatalog catalog, BlogPosts posts, IWebHostEnvironment environment,
    HomeHighlights highlights) : Controller
{
    [HttpGet]
    public Task<IActionResult> Index(CancellationToken cancellationToken) => RenderAsync(false, cancellationToken);

    [HttpGet("/preview", Name = "HomePreview")]
    public async Task<IActionResult> Preview(CancellationToken cancellationToken)
    {
        if (!BlogPreview.Allowed(HttpContext, environment)) return NotFound();
        BlogPreview.Enable(this);
        return await RenderAsync(true, cancellationToken);
    }

    [HttpGet("/About")]
    public IActionResult About()
    {
        if (Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment)) BlogPreview.Enable(this);
        return View();
    }

    private async Task<IActionResult> RenderAsync(bool preview, CancellationToken cancellationToken) =>
        View("Index", new HomePage(await catalog.GetFeaturedAsync(cancellationToken), (await posts.ListAsync(preview, cancellationToken)).Take(3).ToList(),
            await highlights.GetAsync(cancellationToken)));
}

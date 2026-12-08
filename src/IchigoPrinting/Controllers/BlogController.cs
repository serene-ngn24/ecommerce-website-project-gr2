using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[Route("Blog")]
public sealed class BlogController(BlogPosts posts, ProductCatalog catalog, IWebHostEnvironment environment) : Controller
{
    [HttpGet("", Name = "BlogIndex")]
    public IActionResult Index() => View(new BlogIndex(posts.List(preview: false), false));

    [HttpGet("{slug}", Name = "BlogArticle")]
    public Task<IActionResult> Article(string slug, CancellationToken ct) => Read(slug, preview: false, ct);

    [HttpGet("preview", Name = "BlogPreview")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Preview()
    {
        if (!BlogPreview.Allowed(HttpContext, environment)) return NotFound();
        BlogPreview.Enable(this);
        return View("Index", new BlogIndex(posts.List(preview: true), true));
    }

    [HttpGet("preview/{slug}", Name = "BlogPreviewArticle")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PreviewArticle(string slug, CancellationToken ct)
    {
        if (!BlogPreview.Allowed(HttpContext, environment)) return NotFound();
        BlogPreview.Enable(this);
        return await Read(slug, preview: true, ct);
    }

    private async Task<IActionResult> Read(string slug, bool preview, CancellationToken ct)
    {
        var visible = posts.List(preview);
        var post = visible.FirstOrDefault(item => item.Slug == slug);
        if (post is null) return NotFound();
        if (post.CatalogLink is { } link && !await catalog.HasCategoryAsync(link.Category, ct))
            post = post with { CatalogLink = null };
        return View("Article", BlogPosts.Render(post, visible, Request.PathBase.Value ?? "", preview));
    }
}

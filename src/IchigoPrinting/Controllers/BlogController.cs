using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace IchigoPrinting.Controllers;

[Route("Blog")]
public sealed class BlogController(BlogPosts posts, ProductCatalog catalog, IWebHostEnvironment environment) : Controller
{
    [HttpGet("", Name = "BlogIndex")]
    public async Task<IActionResult> Index(CancellationToken ct) => View(new BlogIndex(await posts.ListAsync(preview: false, ct), false));

    [HttpGet("{slug}", Name = "BlogArticle")]
    public Task<IActionResult> Article(string slug, CancellationToken ct) => Read(slug, preview: false, ct);

    [HttpGet("preview", Name = "BlogPreview")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Preview(CancellationToken ct)
    {
        if (!BlogPreview.Allowed(HttpContext, environment)) return NotFound();
        BlogPreview.Enable(this);
        return View("Index", new BlogIndex(await posts.ListAsync(preview: true, ct), true));
    }

    [HttpGet("preview/{slug}", Name = "BlogPreviewArticle")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> PreviewArticle(string slug, CancellationToken ct)
    {
        if (!BlogPreview.Allowed(HttpContext, environment)) return NotFound();
        BlogPreview.Enable(this);
        return await Read(slug, preview: true, ct);
    }

    [Authorize(Roles = "Admin"), HttpGet("admin-preview/{slug}", Name = "BlogAdminPreview")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> AdminPreview(string slug, CancellationToken ct)
    {
        ViewData["AdminBlogPreview"] = true;
        ViewData["NoIndex"] = true;
        Response.Headers.CacheControl = "no-store";
        return Read(slug, preview: true, ct);
    }

    private async Task<IActionResult> Read(string slug, bool preview, CancellationToken ct)
    {
        var visible = await posts.ListAsync(preview, ct);
        var post = visible.FirstOrDefault(item => item.Slug == slug);
        if (post is null) return NotFound();
        if (post.CatalogLink is { } link && !await catalog.HasCategoryAsync(link.Category, ct))
            post = post with { CatalogLink = null };
        return View("Article", BlogPosts.Render(post, visible, Request.PathBase.Value ?? "", preview, ViewData["AdminBlogPreview"] is true));
    }
}

using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class BlogController(AppDbContext db, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await db.BlogPosts.AsNoTracking()
        .Where(p => !p.IsDeleted).OrderByDescending(p => p.PublishedAt).ThenByDescending(p => p.Id).ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Edit(int? id, CancellationToken ct)
    {
        var entry = id.HasValue ? await db.BlogPosts.AsNoTracking().Include(p => p.Images)
            .SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct) : null;
        if (id.HasValue && entry is null) return NotFound();
        await PrepareImagesAsync(ct);
        if (entry is null) return View(new BlogForm());
        return View(new BlogForm
        {
            Id = entry.Id, Title = entry.Title, Author = entry.Author ?? "", SeoTitle = entry.SeoTitle,
            MetaDescription = entry.MetaDescription, Excerpt = entry.Excerpt, Markdown = entry.Markdown,
            TargetQuery = entry.TargetQuery, Published = entry.Status == "published", Featured = entry.Featured,
            CoverFile = entry.CoverImage ?? entry.Images.OrderBy(p => p.Position).FirstOrDefault()?.File
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save(BlogForm form, CancellationToken ct)
    {
        var entry = form.Id.HasValue ? await db.BlogPosts.Include(p => p.Images)
            .SingleOrDefaultAsync(p => p.Id == form.Id && !p.IsDeleted, ct) : null;
        if (form.Id.HasValue && entry is null) return NotFound();
        var files = await PrepareImagesAsync(ct);
        if (!string.IsNullOrWhiteSpace(form.CoverFile) && !files.Contains(form.CoverFile, StringComparer.Ordinal))
            ModelState.AddModelError(nameof(form.CoverFile), "Ảnh bìa không hợp lệ.");
        if (!ModelState.IsValid) return View("Edit", form);

        var slug = entry?.Slug ?? CatalogSlug.FromName(form.Title.Trim(), "bai-viet");
        if (slug.Length > 160) slug = slug[..160].TrimEnd('-');
        if (slug is "preview" or "admin-preview" || (entry is null && await db.BlogPosts.AnyAsync(p => p.Slug == slug, ct)))
        {
            ModelState.AddModelError(nameof(form.Title), "Tiêu đề tạo đường dẫn trùng hoặc không hợp lệ.");
            return View("Edit", form);
        }
        if (entry is null)
        {
            entry = new BlogEntry { Slug = slug, CreatedAt = DateTime.UtcNow };
            db.BlogPosts.Add(entry);
        }
        else entry.UpdatedAt = DateTime.UtcNow;

        // Preserve the metadata and interior images already in the relational tables.
        if (!string.IsNullOrWhiteSpace(form.CoverFile) && !entry.Images.Any(p => p.File == form.CoverFile))
        {
            var selected = await db.Set<BlogPostImageEntry>().AsNoTracking().FirstOrDefaultAsync(p => p.File == form.CoverFile, ct);
            if (selected is null)
            {
                ModelState.AddModelError(nameof(form.CoverFile), "Không tìm thấy thông tin ảnh.");
                return View("Edit", form);
            }
            entry.Images.Add(new BlogPostImageEntry
            {
                File = selected.File, Source = selected.Source, Alt = selected.Alt, Caption = selected.Caption,
                Credit = selected.Credit, License = selected.License, LicenseUrl = selected.LicenseUrl,
                Position = entry.Images.Count == 0 ? 0 : entry.Images.Max(p => p.Position) + 1
            });
        }
        entry.CoverImage = string.IsNullOrWhiteSpace(form.CoverFile) ? null : form.CoverFile;
        entry.Title = form.Title.Trim();
        entry.Author = form.Author.Trim();
        entry.SeoTitle = form.SeoTitle.Trim();
        entry.MetaDescription = form.MetaDescription.Trim();
        entry.Excerpt = form.Excerpt.Trim();
        entry.TargetQuery = form.TargetQuery?.Trim() ?? "";
        entry.Markdown = form.Markdown;
        entry.Status = form.Published ? "published" : "draft";
        entry.PublishedAt = form.Published ? entry.PublishedAt ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) : null;
        entry.Featured = form.Featured;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            ModelState.AddModelError(string.Empty, "Không lưu được bài viết. Kiểm tra dữ liệu hoặc đường dẫn trùng.");
            return View("Edit", form);
        }
        TempData["Notice"] = "Đã lưu bài viết.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var entry = await db.BlogPosts.SingleOrDefaultAsync(p => p.Id == id && !p.IsDeleted, ct);
        if (entry is null) return NotFound();
        entry.IsDeleted = true;
        entry.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = "Đã xóa bài viết.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string[]> PrepareImagesAsync(CancellationToken ct)
    {
        var directory = Path.Combine(environment.WebRootPath, "images", "blog");
        var files = await db.Set<BlogPostImageEntry>().AsNoTracking().Select(p => p.File).Distinct().ToListAsync(ct);
        var result = files.Where(p => p == Path.GetFileName(p) && System.IO.File.Exists(Path.Combine(directory, p)))
            .OrderBy(p => p, StringComparer.Ordinal).ToArray();
        ViewData["BlogImages"] = result;
        return result;
    }
}

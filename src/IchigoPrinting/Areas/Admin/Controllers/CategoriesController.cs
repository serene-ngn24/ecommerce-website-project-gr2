using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class CategoriesController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? id, CancellationToken cancellationToken)
    {
        var category = id is int categoryId
            ? await db.Categories.AsNoTracking().SingleOrDefaultAsync(item => item.Id == categoryId, cancellationToken)
            : null;
        if (id.HasValue && category is null) return NotFound();

        var form = category is null ? new CategoryForm() : new CategoryForm
        {
            Name = category.Name, Description = category.Description, IsActive = category.IsActive
        };
        return View(await EditorAsync(id, form, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Save(int? id, [Bind(Prefix = "Form")] CategoryForm form, CancellationToken cancellationToken)
    {
        var category = id is int categoryId
            ? await db.Categories.SingleOrDefaultAsync(item => item.Id == categoryId, cancellationToken)
            : null;
        if (id.HasValue && category is null) return NotFound();
        if (!ModelState.IsValid) return View("Index", await EditorAsync(id, form, cancellationToken));

        var name = form.Name.Trim();
        var slug = category?.Slug ?? CatalogSlug.FromName(name, "danh-muc");
        if (category is null && await db.Categories.AnyAsync(item => item.Slug == slug, cancellationToken))
        {
            ModelState.AddModelError("Form.Name", "Tên này tạo đường dẫn trùng với danh mục đã có.");
            return View("Index", await EditorAsync(id, form, cancellationToken));
        }

        if (category is null)
        {
            category = new Category { Name = name, Slug = slug, CreatedAt = DateTime.UtcNow };
            db.Categories.Add(category);
        }
        else
        {
            category.Name = name;
            category.UpdatedAt = DateTime.UtcNow;
        }
        category.Description = form.Description?.Trim();
        category.IsActive = form.IsActive;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            ModelState.AddModelError(string.Empty, "Không lưu được danh mục. Kiểm tra lại tên rồi thử lại.");
            return View("Index", await EditorAsync(id, form, cancellationToken));
        }
        TempData["Notice"] = "Đã lưu danh mục.";
        return RedirectToAction(nameof(Index), new { id = category.Id });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await db.Categories.Where(category => category.Id == id && !category.Products.Any())
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            if (!await db.Categories.AnyAsync(category => category.Id == id, cancellationToken)) return NotFound();
            TempData["Error"] = "Danh mục còn sản phẩm. Chuyển các sản phẩm sang danh mục khác trước khi xóa.";
            return RedirectToAction(nameof(Index), new { id });
        }
        TempData["Notice"] = "Đã xóa danh mục.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CategoryEditor> EditorAsync(int? id, CategoryForm form, CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(category => category.Name)
            .Select(category => new AdminCategoryRow(category.Id, category.Name, category.Slug, category.IsActive,
                category.Products.Count(), category.Products.Count(product => category.IsActive && product.IsActive &&
                    product.Options.Any(option => option.IsActive))))
            .ToListAsync(cancellationToken);
        return new CategoryEditor(id, form, categories);
    }
}

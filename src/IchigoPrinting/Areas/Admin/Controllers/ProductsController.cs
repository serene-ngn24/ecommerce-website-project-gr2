using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class ProductsController(AppDbContext db, ProductImages images) : Controller
{
[HttpGet]
    public async Task<IActionResult> Index(
        string? keyword,
        int? categoryId,
        bool? visible,
        CancellationToken cancellationToken)
    {
        var rows = db.Products.AsNoTracking().Select(product => new
        {
            product.Id,
            product.Name,
            product.ImagePath,
            product.CategoryId,
            Category = product.Category.Name,
            product.IsActive,
            MinimumPrice = product.Options
                .Where(option => option.IsActive)
                .Min(option => (long?)option.ReferencePrice),
            IsVisible = product.IsActive
                && product.Category.IsActive
                && product.Options.Any(option => option.IsActive)
        });

        var total = await rows.CountAsync(cancellationToken);
        var visibleCount = await rows.CountAsync(
            product => product.IsVisible, cancellationToken);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            var terms = SearchText.Normalize(term)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);

            var findId = int.TryParse(term, out var id);

            if (terms.Length == 0)
            {
                rows = rows.Where(product => findId && product.Id == id);
            }
            else
            {
                var candidates = await rows
                    .Select(product => new { product.Id, product.Name })
                    .ToListAsync(cancellationToken);

                var matchingIds = candidates
                    .Where(product => terms.All(searchTerm =>
                        SearchText.Normalize(product.Name)
                            .Contains(searchTerm, StringComparison.Ordinal)))
                    .Select(product => product.Id)
                    .ToArray();

                rows = rows.Where(product =>
                    matchingIds.Contains(product.Id)
                    || (findId && product.Id == id));
            }
        }

        if (categoryId is int category)
        {
            rows = rows.Where(product => product.CategoryId == category);
        }

        if (visible is bool isVisible)
        {
            rows = rows.Where(product => product.IsVisible == isVisible);
        }

        var products = await rows
            .OrderBy(product => product.Id)
            .Select(product => new AdminProductRow(
                product.Id,
                product.Name,
                product.ImagePath,
                product.CategoryId,
                product.Category,
                product.MinimumPrice,
                product.IsActive,
                product.IsVisible))
            .ToListAsync(cancellationToken);

        return View(new AdminProductList(
            products,
            await CategoriesAsync(cancellationToken),
            keyword,
            categoryId,
            visible,
            total,
            visibleCount));
    }


    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        View("Edit", await EditorAsync(null, new ProductForm(), cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return NotFound();

        var form = new ProductForm
        {
            Name = product.Name, CategoryId = product.CategoryId, Description = product.Description,
            IsActive = product.IsActive, IsFeatured = product.IsFeatured
        };
        return View(await EditorAsync(product, form, cancellationToken));
    }

    [HttpPost, RequestSizeLimit(ProductImages.MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ProductImages.MaximumBytes)]
    public async Task<IActionResult> Save(int? id, [Bind(Prefix = "Form")] ProductForm form, CancellationToken cancellationToken)
    {
        var product = id is int productId
            ? await db.Products.SingleOrDefaultAsync(item => item.Id == productId, cancellationToken)
            : null;
        if (id.HasValue && product is null) return NotFound();
        if (!ModelState.IsValid) return View("Edit", await EditorAsync(product, form, cancellationToken));

        if (!await db.Categories.AnyAsync(category => category.Id == form.CategoryId, cancellationToken))
            ModelState.AddModelError("Form.CategoryId", "Danh mục không còn tồn tại.");

        var name = form.Name.Trim();
        var slug = product?.Slug ?? CatalogSlug.FromName(name, "san-pham");
        if (product is null && await db.Products.AnyAsync(item => item.Slug == slug, cancellationToken))
            ModelState.AddModelError("Form.Name", "Tên này tạo đường dẫn trùng với sản phẩm đã có.");
        if (form.Image is null && product is null)
            ModelState.AddModelError("Form.Image", "Chọn ảnh cho sản phẩm mới.");

        if (!ModelState.IsValid) return View("Edit", await EditorAsync(product, form, cancellationToken));

        string? uploaded = null;
        if (form.Image is not null)
        {
            uploaded = await images.StoreAsync(form.Image, cancellationToken);
            if (uploaded is null)
            {
                ModelState.AddModelError("Form.Image", "Tải ảnh JPG hoặc PNG hợp lệ, dung lượng tối đa 5 MB.");
                return View("Edit", await EditorAsync(product, form, cancellationToken));
            }
        }

        var now = DateTime.UtcNow;
        var previousPath = product?.ImagePath;
        if (product is null)
        {
            product = new Product { Name = name, Slug = slug, Description = form.Description.Trim(), ImagePath = uploaded!, CreatedAt = now };
            db.Products.Add(product);
        }
        else
        {
            product.Name = name;
            product.Description = form.Description.Trim();
            product.UpdatedAt = now;
            if (uploaded is not null) product.ImagePath = uploaded;
        }
        product.CategoryId = form.CategoryId;
        product.IsActive = form.IsActive;
        product.IsFeatured = form.IsFeatured;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            if (uploaded is not null) images.DiscardNewUpload(uploaded);
            ModelState.AddModelError(string.Empty, "Không lưu được sản phẩm. Kiểm tra lại tên và danh mục rồi thử lại.");
            if (!id.HasValue) product = null;
            else product!.ImagePath = previousPath!;
            return View("Edit", await EditorAsync(product, form, cancellationToken));
        }

        TempData["Notice"] = "Đã lưu sản phẩm.";
        return RedirectToAction(nameof(Edit), new { id = product.Id });
    }

    [HttpPost]
    public async Task<IActionResult> SetVisibility(int id, bool isActive, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        var updated = await db.Products.Where(product => product.Id == id).ExecuteUpdateAsync(setters => setters
            .SetProperty(product => product.IsActive, isActive)
            .SetProperty(product => product.UpdatedAt, DateTime.UtcNow), cancellationToken);
        if (updated == 0) return NotFound();

        TempData["Notice"] = isActive ? "Đã bật sản phẩm." : "Đã ẩn sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Option(int id, int? optionId, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return NotFound();
        var option = optionId is int existingId ? await db.ProductOptions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == existingId && item.ProductId == id, cancellationToken) : null;
        if (optionId.HasValue && option is null) return NotFound();

        var form = option is null ? new ProductOptionForm() : new ProductOptionForm
        {
            Size = option.Size, Material = option.Material, PrintSides = option.PrintSides,
            ReferencePrice = option.ReferencePrice, IsActive = option.IsActive
        };
        return View(new ProductOptionEditor(id, product.Name, optionId, form));
    }

    [HttpPost]
    public async Task<IActionResult> SaveOption(int id, int? optionId, [Bind(Prefix = "Form")] ProductOptionForm form,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (product is null) return NotFound();
        var options = await db.ProductOptions.Where(item => item.ProductId == id).ToListAsync(cancellationToken);
        var option = optionId.HasValue ? options.Find(item => item.Id == optionId.Value) : null;
        if (optionId.HasValue && option is null) return NotFound();

        if (ModelState.IsValid)
        {
            var size = NormalizeSpecification(form.Size);
            var material = NormalizeSpecification(form.Material);
            if (options.Any(item => item.Id != optionId && item.PrintSides == form.PrintSides &&
                string.Equals(NormalizeSpecification(item.Size), size, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(NormalizeSpecification(item.Material), material, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(string.Empty, "Tổ hợp kích thước, chất liệu và số mặt in đã tồn tại.");
            }
            if (option is not null && (option.Size != size || option.Material != material || option.PrintSides != form.PrintSides) &&
                (await db.OrderItemRevisions.AnyAsync(item => item.ProductOptionId == option.Id, cancellationToken) ||
                 await db.CartItems.AnyAsync(item => item.ProductOptionId == option.Id, cancellationToken)))
            {
                ModelState.AddModelError(string.Empty, "Quy cách đã được sử dụng. Có thể đổi giá hoặc ẩn quy cách. Hãy tạo quy cách mới để đổi thông số.");
            }
            if (ModelState.IsValid)
            {
                var now = DateTime.UtcNow;
                if (option is null)
                {
                    option = new ProductOption { ProductId = id, Size = size, Material = material, CreatedAt = now };
                    db.ProductOptions.Add(option);
                }
                else
                {
                    option.Size = size;
                    option.Material = material;
                    option.UpdatedAt = now;
                }
                option.PrintSides = form.PrintSides;
                option.ReferencePrice = form.ReferencePrice!.Value;
                option.IsActive = form.IsActive;
                try
                {
                    await db.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateException exception) when (exception.InnerException is SqliteException
                    { SqliteExtendedErrorCode: 1811 } sqlite &&
                    sqlite.Message.Contains("ProductOption_ReferencePrice_BelowPromotion", StringComparison.Ordinal))
                {
                    ModelState.AddModelError("Form.ReferencePrice",
                        "Giá tham khảo phải cao hơn giá ưu đãi của các chương trình đang chạy hoặc đã lên lịch.");
                    return View("Option", new ProductOptionEditor(id, product.Name, optionId, form));
                }
                await transaction.CommitAsync(cancellationToken);
                TempData["Notice"] = "Đã lưu quy cách và giá tham khảo.";
                return RedirectToAction(nameof(Edit), new { id });
            }
        }

        return View("Option", new ProductOptionEditor(id, product.Name, optionId, form));
    }

    private static string NormalizeSpecification(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Normalize();

    private Task<List<AdminCategoryChoice>> CategoriesAsync(CancellationToken cancellationToken) => db.Categories.AsNoTracking()
        .OrderBy(category => category.Name)
        .Select(category => new AdminCategoryChoice(category.Id, category.Name, category.IsActive))
        .ToListAsync(cancellationToken);

    private async Task<ProductEditor> EditorAsync(Product? product, ProductForm form, CancellationToken cancellationToken)
    {
        var options = product is null ? [] : await db.ProductOptions.AsNoTracking().Where(option => option.ProductId == product.Id)
            .OrderBy(option => option.Id)
            .Select(option => new AdminOptionRow(option.Id, option.Size, option.Material, option.PrintSides,
                option.ReferencePrice, option.IsActive))
            .ToListAsync(cancellationToken);
        return new ProductEditor(product?.Id, form, await CategoriesAsync(cancellationToken), product?.ImagePath, options);
    }
}

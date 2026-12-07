using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed class ProductForm
{
    [Required(ErrorMessage = "Nhập tên sản phẩm."), StringLength(200)]
    public string Name { get; set; } = "";

    [Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Nhập mô tả sản phẩm.")]
    public string Description { get; set; } = "";

    public IFormFile? Image { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsFeatured { get; set; }
}

public sealed class ProductOptionForm
{
    [Required(ErrorMessage = "Nhập kích thước."), StringLength(100)]
    public string Size { get; set; } = "";

    [Required(ErrorMessage = "Nhập chất liệu."), StringLength(100)]
    public string Material { get; set; } = "";

    [Range(1, 2, ErrorMessage = "Chọn một hoặc hai mặt in.")]
    public int PrintSides { get; set; } = 1;

    [Required(ErrorMessage = "Nhập giá tham khảo.")]
    [Range(typeof(long), "0", "9223372036854775807", ErrorMessage = "Giá tham khảo phải là số nguyên không âm.")]
    public long? ReferencePrice { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class CategoryForm
{
    [Required(ErrorMessage = "Nhập tên danh mục."), StringLength(100)]
    public string Name { get; set; } = "";

    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record AdminCategoryChoice(int Id, string Name, bool IsActive);
public sealed record AdminProductRow(int Id, string Name, string ImagePath, int CategoryId, string Category, long? MinimumPrice,
    bool IsActive, bool IsVisible);
public sealed record AdminProductList(IReadOnlyList<AdminProductRow> Products, IReadOnlyList<AdminCategoryChoice> Categories,
    string? Keyword, int? CategoryId, bool? Visible, int TotalProducts, int VisibleProducts);
public sealed record AdminOptionRow(int Id, string Size, string Material, int PrintSides, long ReferencePrice, bool IsActive);
public sealed record ProductEditor(int? Id, ProductForm Form, IReadOnlyList<AdminCategoryChoice> Categories,
    string? ImagePath, IReadOnlyList<AdminOptionRow> Options);
public sealed record ProductOptionEditor(int ProductId, string ProductName, int? OptionId, ProductOptionForm Form);
public sealed record AdminCategoryRow(int Id, string Name, string Slug, bool IsActive, int ProductCount, int VisibleCount);
public sealed record CategoryEditor(int? Id, CategoryForm Form, IReadOnlyList<AdminCategoryRow> Categories);

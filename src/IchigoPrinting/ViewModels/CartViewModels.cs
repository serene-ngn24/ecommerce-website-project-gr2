using System.ComponentModel.DataAnnotations;
using IchigoPrinting.Models;

namespace IchigoPrinting.ViewModels;

public sealed class AddCartItemInput
{
    [Range(1, int.MaxValue)]
    public int ProductOptionId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; } = 1;

    [StringLength(2000)]
    public string? CustomerNote { get; set; }
}

public sealed class UpdateCartQuantityInput
{
    [Range(1, int.MaxValue)]
    public int CartItemId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [Required]
    public string ConcurrencyToken { get; set; } = "";
}

public sealed class RemoveCartItemInput
{
    [Range(1, int.MaxValue)]
    public int CartItemId { get; set; }

    [Required]
    public string ConcurrencyToken { get; set; } = "";
}

public sealed record CartDesignFile(int Id, string OriginalFileName, PrintSide Side, int VersionNumber,
    DesignReviewStatus ReviewStatus);

public sealed record CartLine(int Id, int ProductId, int ProductOptionId, string ProductName, string ImagePath,
    string Size, string Material, int PrintSides, int Quantity, string? CustomerNote,
    string ConcurrencyToken, long ReferenceUnitPrice, long CurrentUnitPrice, decimal LineTotal,
    bool IsAvailable, IReadOnlyList<CartDesignFile> DesignFiles, string ProductSlug = "");

public sealed record CartSuggestion(int ProductId, string Slug, string Name, string ImagePath, long StartingPrice);

public sealed record CartComboItem(int ProductId, int ProductOptionId, string Slug, string Name,
    string ImagePath, string Size, string Material, int PrintSides, long UnitPrice, bool IsInCart);

public sealed record CartCombo(string Name, string Description, IReadOnlyList<CartComboItem> Items,
    long AdditionalCost, decimal BudgetRatio, bool IsWithinBudget);

public sealed record CartPage(IReadOnlyList<CartLine> Items, IReadOnlyList<CartSuggestion> Suggestions,
    IReadOnlyList<CartCombo> Combos, decimal Subtotal, long TotalQuantity, bool HasDetailsRoute);

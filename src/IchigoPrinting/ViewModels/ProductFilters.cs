using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace IchigoPrinting.ViewModels;

public sealed class ProductFilters : IValidatableObject
{
    // Keep the inclusive integer range accepted by the original price filter.
    private const long MaximumFilterPrice = 9_007_199_254_740_991;

    public string? Keyword { get; set; }
    public string? Category { get; set; }
    public string? Sort { get; set; }
    public string? MinPrice { get; set; }
    public string? MaxPrice { get; set; }
    public string? Size { get; set; }
    public string? Material { get; set; }
    public string? PrintSides { get; set; }

    public long? MinimumReferencePrice => ReadPrice(MinPrice);
    public long? MaximumReferencePrice => ReadPrice(MaxPrice);
    public string? CategorySlug => Category?.Trim().ToLowerInvariant() is { Length: > 0 } slug && slug != "all" ? slug : null;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var min = MinimumReferencePrice;
        var max = MaximumReferencePrice;
        if (!string.IsNullOrWhiteSpace(MinPrice) && min is null)
        {
            yield return new ValidationResult("Giá từ phải là số nguyên không âm, đơn vị đồng.", [nameof(MinPrice)]);
        }

        if (!string.IsNullOrWhiteSpace(MaxPrice) && max is null)
        {
            yield return new ValidationResult("Giá đến phải là số nguyên không âm, đơn vị đồng.", [nameof(MaxPrice)]);
        }

        if (min > max)
        {
            yield return new ValidationResult("Giá từ không được lớn hơn giá đến.", [nameof(MinPrice), nameof(MaxPrice)]);
        }

        if (!string.IsNullOrWhiteSpace(PrintSides) && PrintSides is not ("1" or "2"))
        {
            yield return new ValidationResult("Số mặt in phải là 1 hoặc 2.", [nameof(PrintSides)]);
        }
    }

    private static long? ReadPrice(string? raw)
    {
        var value = raw?.Trim();
        return !string.IsNullOrEmpty(value) && value.All(char.IsAsciiDigit) &&
            long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var price) && price <= MaximumFilterPrice
            ? price
            : null;
    }
}

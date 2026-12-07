using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace IchigoPrinting.Areas.Admin.Controllers;

internal static class CatalogSlug
{
    internal static string FromName(string name, string fallback)
    {
        var text = name.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var plain = new string(text.Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray());
        var slug = Regex.Replace(plain, "[^a-z0-9]+", "-").Trim('-');
        return slug.Length > 0 ? slug : $"{fallback}-{Guid.NewGuid():N}";
    }
}

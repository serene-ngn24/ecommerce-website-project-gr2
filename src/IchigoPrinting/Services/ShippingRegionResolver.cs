using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using IchigoPrinting.ViewModels;

namespace IchigoPrinting.Services;

// Region codes and address clues are deployment configuration, never tariff data.
public sealed class ShippingRegionResolver(IConfiguration configuration)
{
    private readonly Rule[] rules = configuration.GetSection("Shipping:AddressRules").Get<Rule[]>() ?? [];
    public bool IsConfigured => rules.Length > 0;

    public ShippingResolution Resolve(string? province, string? ward, string? address,
        IReadOnlyList<ShippingRegionChoice> regions)
    {
        if (!IsConfigured) return new("unconfigured", null);
        var city = Normalize(province);
        if (city.Length == 0 || string.IsNullOrWhiteSpace(address)) return new("incomplete", null);
        if (city is not ("ho chi minh" or "tp ho chi minh" or "thanh pho ho chi minh" or
            "tp hcm" or "tphcm" or "hcm" or "sai gon"))
            return new("outside", null);
        var location = Normalize(address);
        var matches = rules.Where(rule => rule.Clues?.Any(clue =>
            Regex.IsMatch(location, @"(?:^| )" + Regex.Escape(Normalize(clue)) + @"(?: |$)")) == true).ToArray();
        if (matches.Length > 1) return new("ambiguous", null);
        if (matches.Length == 0) return new(
            Regex.IsMatch(location, @"(?:^| )(?:quan|huyen|thi xa|thanh pho)(?: |$)")
                ? "unknown" : "missing-district", null);
        var match = matches[0];
        // A district name alone is not a useful delivery estimate. Ward is optional.
        var withoutLocality = location;
        foreach (var clue in match.Clues ?? [])
            withoutLocality = Regex.Replace(withoutLocality,
                @"(?:^| )" + Regex.Escape(Normalize(clue)) + @"(?: |$)", " ").Trim();
        if (withoutLocality.Length < 3 || !Regex.IsMatch(withoutLocality, @"[a-z]{2}"))
            return new("insufficient-address", null);
        var region = regions.SingleOrDefault(value => value.Code.Equals(match.Code, StringComparison.OrdinalIgnoreCase));
        return region is null ? new("unknown", null) : new("resolved", region, match.Locality);
    }

    private static string Normalize(string? value)
    {
        var normalized = (value ?? "").ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) builder.Append(ch);
        normalized = builder.ToString().Normalize(NormalizationForm.FormC);
        normalized = Regex.Replace(normalized, @"\bq\.?\s*(\d+)\b", "quan $1");
        return Regex.Replace(normalized, @"[^a-z0-9]+", " ").Trim();
    }

    public sealed class Rule
    {
        public string Code { get; set; } = "";
        public string Locality { get; set; } = "";
        public string[] Clues { get; set; } = [];
    }
}

public sealed record ShippingResolution(string Status, ShippingRegionChoice? Region, string? Locality = null);

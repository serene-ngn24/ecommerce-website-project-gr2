using System.Globalization;
using System.Text;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

/// <summary>Result of pricing one delivery choice. Payable = OriginalFee - Support.</summary>
public sealed record ShippingPrice(bool Ok, string? Error, DeliveryMethod Method = DeliveryMethod.HomeDelivery,
    string RegionCode = "", string ProvinceName = "", string WardName = "", long OriginalFee = 0, long Support = 0,
    bool IsEstimate = false, bool PickupAvailable = false, string? ProgramName = null, bool InnerCity = false)
{
    public long Payable => OriginalFee - Support;
}

/// <summary>
/// The single place that prices delivery for checkout, the customer address change (BR08) and the staff quote.
/// Only the domestic leg (Ho Chi Minh City warehouse to the customer) is charged here; the Korea to Vietnam leg is
/// part of the product price in the quote.
/// </summary>
public sealed class ShippingPricing(AppDbContext db, GhnShipping carrier, TimeProvider clock, ILogger<ShippingPricing> log)
{
    // The 78 wards formed from the urban districts of Ho Chi Minh City before the 2025 merger
    // (Resolution 1685/NQ-UBTVQH15, items 1 to 78). Củ Chi, Hóc Môn, Bình Chánh, Nhà Bè, Cần Giờ and the former
    // Bình Dương and Bà Rịa - Vũng Tàu areas are outside this list. Admin can change the list on Admin > Giao hàng.
    public static readonly string[] DefaultInnerWardNames =
    [
        "Sài Gòn", "Tân Định", "Bến Thành", "Cầu Ông Lãnh", "Bàn Cờ", "Xuân Hòa", "Nhiêu Lộc", "Xóm Chiếu", "Khánh Hội",
        "Vĩnh Hội", "Chợ Quán", "An Đông", "Chợ Lớn", "Bình Tây", "Bình Tiên", "Bình Phú", "Phú Lâm", "Tân Thuận",
        "Phú Thuận", "Tân Mỹ", "Tân Hưng", "Chánh Hưng", "Phú Định", "Bình Đông", "Diên Hồng", "Vườn Lài", "Hòa Hưng",
        "Minh Phụng", "Bình Thới", "Hòa Bình", "Phú Thọ", "Đông Hưng Thuận", "Trung Mỹ Tây", "Tân Thới Hiệp", "Thới An",
        "An Phú Đông", "An Lạc", "Bình Tân", "Tân Tạo", "Bình Trị Đông", "Bình Hưng Hòa", "Gia Định", "Bình Thạnh",
        "Bình Lợi Trung", "Thạnh Mỹ Tây", "Bình Quới", "Hạnh Thông", "An Nhơn", "Gò Vấp", "An Hội Đông", "Thông Tây Hội",
        "An Hội Tây", "Đức Nhuận", "Cầu Kiệu", "Phú Nhuận", "Tân Sơn Hòa", "Tân Sơn Nhất", "Tân Hòa", "Bảy Hiền",
        "Tân Bình", "Tân Sơn", "Tây Thạnh", "Tân Sơn Nhì", "Phú Thọ Hòa", "Tân Phú", "Phú Thạnh", "Hiệp Bình", "Thủ Đức",
        "Tam Bình", "Linh Xuân", "Tăng Nhơn Phú", "Long Bình", "Long Phước", "Long Trường", "Cát Lái", "Bình Trưng",
        "Phước Long", "An Khánh"
    ];

    public bool CarrierConfigured => carrier.IsConfigured;

    public async Task<ShippingSettings> SettingsAsync(CancellationToken ct)
    {
        var settings = await db.ShippingSettings.SingleOrDefaultAsync(item => item.Id == 1, ct);
        if (settings is not null) return settings;
        settings = new ShippingSettings
        {
            Id = 1,
            PickupAddress = "Ichigo Printing Studio (địa chỉ minh họa), 12 Đường Mẫu, Phường Bến Thành, TP. Hồ Chí Minh",
            PickupHours = "9:00 đến 18:00, thứ Hai đến thứ Bảy"
        };
        db.ShippingSettings.Add(settings);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another request created the row first.
            db.Entry(settings).State = EntityState.Detached;
            return await db.ShippingSettings.SingleAsync(item => item.Id == 1, ct);
        }
        return settings;
    }

    /// <summary>GHN province of Ho Chi Minh City, matched by name in GHN's two-level list.</summary>
    public async Task<GhnPlace?> CityAsync(CancellationToken ct) =>
        (await carrier.ProvincesAsync(ct))?.FirstOrDefault(item => Fold(item.Name).Contains("ho chi minh"));

    public async Task<IReadOnlySet<int>> InnerWardIdsAsync(CancellationToken ct)
    {
        var settings = await SettingsAsync(ct);
        var saved = settings.InnerWardIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.TryParse(value, out var id) ? id : 0).Where(id => id > 0).ToHashSet();
        if (saved.Count > 0) return saved;
        // First use: match the default names against GHN's ward list of the city and save the ids.
        var city = await CityAsync(ct);
        var wards = city is null ? null : await carrier.WardsAsync(city.Id, ct);
        if (wards is null) return saved;
        var wanted = DefaultInnerWardNames.Select(name => Fold("Phường " + name)).ToHashSet();
        var ids = wards.Where(ward => wanted.Contains(Fold(ward.Name))).Select(ward => ward.Id).ToHashSet();
        if (ids.Count < DefaultInnerWardNames.Length)
            log.LogWarning("Matched {Count} of {Total} default inner Ho Chi Minh City wards in GHN data.", ids.Count, DefaultInnerWardNames.Length);
        settings.InnerWardIds = string.Join(',', ids.Order());
        await db.SaveChangesAsync(ct);
        return ids;
    }

    /// <summary>Store pickup is offered only for inner city wards, and only while the admin keeps it enabled.</summary>
    public async Task<bool> PickupAvailableAsync(int wardId, CancellationToken ct) =>
        (await SettingsAsync(ct)).PickupEnabled && (await InnerWardIdsAsync(ct)).Contains(wardId);

    /// <summary>Prices delivery to one ward. goodsAmount is the goods total the free shipping programs compare with.</summary>
    public async Task<ShippingPrice> PriceAsync(DeliveryMethod method, int provinceId, int wardId, string addressLine,
        long quantity, long goodsAmount, CancellationToken ct)
    {
        var provinces = await carrier.ProvincesAsync(ct);
        if (provinces is null) return new(false, "Chưa tải được danh sách địa chỉ của Giao Hàng Nhanh. Vui lòng thử lại sau ít phút.");
        var province = provinces.FirstOrDefault(item => item.Id == provinceId);
        if (province is null) return new(false, GhnShipping.Describe("invalid-province"));
        var wards = await carrier.WardsAsync(provinceId, ct);
        var ward = wards?.FirstOrDefault(item => item.Id == wardId);
        if (ward is null) return new(false, GhnShipping.Describe("invalid-ward"));

        var settings = await SettingsAsync(ct);
        var inner = (await InnerWardIdsAsync(ct)).Contains(wardId);
        var pickupAvailable = settings.PickupEnabled && inner;

        if (method == DeliveryMethod.StorePickup)
        {
            return pickupAvailable
                ? new(true, null, method, "PICKUP", province.Name, ward.Name, 0, 0, false, true, null, inner)
                : new(false, "Nhận tại cửa hàng chỉ áp dụng cho địa chỉ thuộc nội thành TP.HCM cũ.");
        }

        if (string.IsNullOrWhiteSpace(addressLine)) return new(false, GhnShipping.Describe("incomplete"));
        var quote = await carrier.QuoteAsync(provinceId, wardId, addressLine, quantity, ct);
        long fee;
        var estimate = false;
        string code;
        if (quote.Fee is long ghnFee)
        {
            fee = ghnFee;
            code = quote.RegionCode;
        }
        else if (quote.Status is "error" or "unconfigured")
        {
            // GHN is down or not set up: the address is still valid, so the admin fallback fee is used and marked
            // as an estimate. Staff confirm the fee when they build the quote.
            fee = inner ? settings.FallbackInnerFee : settings.FallbackOuterFee;
            estimate = true;
            code = $"EST-{wardId}";
        }
        else
        {
            return new(false, GhnShipping.Describe(quote.Status));
        }

        var (support, program) = await SupportAsync(fee, goodsAmount, inner, ct);
        return new(true, null, method, code, province.Name, ward.Name, fee, support, estimate, pickupAvailable, program, inner);
    }

    /// <summary>Best active free shipping program for this goods amount: the one that takes the most off the fee.</summary>
    public async Task<(long Support, string? Program)> SupportAsync(long fee, long goodsAmount, bool innerCity, CancellationToken ct)
    {
        if (fee <= 0) return (0, null);
        var now = clock.GetUtcNow().UtcDateTime;
        var programs = await db.FreeShippingPrograms.AsNoTracking()
            .Where(item => item.IsActive && item.StartAt <= now && item.EndAt > now && item.MinimumGoodsAmount <= goodsAmount &&
                (!item.InnerCityOnly || innerCity))
            .ToListAsync(ct);
        var best = programs.Select(item => (Support: Math.Min(fee, item.MaximumSupport ?? fee), item.Name))
            .OrderByDescending(item => item.Support).FirstOrDefault();
        return best.Support > 0 ? (best.Support, best.Name) : (0, null);
    }

    /// <summary>Smallest goods amount still missing for any active program, for the "mua thêm" hint.</summary>
    public async Task<long?> MissingForFreeShippingAsync(long goodsAmount, bool innerCity, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var thresholds = await db.FreeShippingPrograms.AsNoTracking()
            .Where(item => item.IsActive && item.StartAt <= now && item.EndAt > now && item.MinimumGoodsAmount > goodsAmount &&
                (!item.InnerCityOnly || innerCity))
            .Select(item => item.MinimumGoodsAmount).ToListAsync(ct);
        return thresholds.Count == 0 ? null : thresholds.Min() - goodsAmount;
    }

    /// <summary>Ward id of an order priced through GHN ("GHN-123" or "EST-123"), used to know if it is inner city.</summary>
    public static int? WardIdOf(string? regionCode) =>
        regionCode is not null && (regionCode.StartsWith("GHN-") || regionCode.StartsWith("EST-")) &&
        int.TryParse(regionCode[4..], out var id) ? id : null;

    internal static string Fold(string value)
    {
        var text = value.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var plain = new string(text.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return System.Text.RegularExpressions.Regex.Replace(plain.Replace(".", " "), @"\s+", " ").Trim();
    }
}

/// <summary>JSON shape of a delivery estimate, shared by the customer order page and the staff order page.</summary>
public static class ShippingEstimateJson
{
    public static object From(ShippingPrice price, bool pickupAvailable) => price.Ok
        ? (object)new
        {
            ok = true, method = price.Method.ToString(), originalFee = price.OriginalFee, support = price.Support,
            payable = price.Payable, estimate = price.IsEstimate, pickupAvailable, program = price.ProgramName,
            locality = $"{price.WardName}, {price.ProvinceName}"
        }
        : new { ok = false, error = price.Error, pickupAvailable };
}

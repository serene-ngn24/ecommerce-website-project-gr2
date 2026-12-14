using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace IchigoPrinting.Services;

// Shipping fee from Giao Hàng Nhanh (GHN), using the two-level address model (province and ward)
// that GHN uses after Vietnam's administrative merger of 01/07/2025.
// Token and ShopId come from configuration (environment variables or user secrets), never from the repository.
public sealed class GhnOptions
{
    public string BaseUrl { get; set; } = "https://dev-online-gateway.ghn.vn/shiip/public-api/";
    public string? Token { get; set; }
    public int ShopId { get; set; }

    // The catalog has no parcel weight per product. These defaults are an estimate for light printed goods
    // and can be changed in configuration without code changes.
    public int GramsPerItem { get; set; } = 100;
    public int MinimumWeightGrams { get; set; } = 200;
}

public sealed record GhnPlace(int Id, string Name);

public sealed record GhnFeeQuote(string Status, long? Fee = null, GhnPlace? Province = null, GhnPlace? Ward = null)
{
    public string RegionCode => $"GHN-{Ward?.Id}";
}

public sealed class GhnShipping(HttpClient http, IMemoryCache cache, IConfiguration configuration, ILogger<GhnShipping> log)
{
    private static readonly TimeSpan PlacesLifetime = TimeSpan.FromHours(12);
    private const int PageSize = 200;
    private readonly GhnOptions options = ReadOptions(configuration, log);

    // Read by hand so a mistyped value (for example a ShopId copied together with the shop label) turns GHN off
    // with a warning instead of failing every checkout request.
    private static GhnOptions ReadOptions(IConfiguration configuration, ILogger log)
    {
        var section = configuration.GetSection("Ghn");
        var options = new GhnOptions { Token = section["Token"]?.Trim() };
        if (section["BaseUrl"] is { Length: > 0 } baseUrl) options.BaseUrl = baseUrl.Trim();
        if (int.TryParse(section["GramsPerItem"], out var grams) && grams > 0) options.GramsPerItem = grams;
        if (int.TryParse(section["MinimumWeightGrams"], out var minimum) && minimum > 0) options.MinimumWeightGrams = minimum;
        var shopId = section["ShopId"]?.Trim();
        if (int.TryParse(shopId, out var id) && id > 0) options.ShopId = id;
        else if (!string.IsNullOrEmpty(shopId))
            log.LogWarning("Ghn:ShopId must be the numeric shop id only. GHN shipping stays off until it is fixed.");
        return options;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.Token) && options.ShopId > 0;

    /// <summary>GHN's reason for the last failed call in this request (HTTP status and GHN message), for diagnostics.</summary>
    public string? LastError { get; private set; }

    public Task<IReadOnlyList<GhnPlace>?> ProvincesAsync(CancellationToken ct) =>
        CachedAsync("ghn:provinces", () => LoadPlacesAsync("v3/master-data/province/all", ct));

    public Task<IReadOnlyList<GhnPlace>?> WardsAsync(int provinceId, CancellationToken ct) => provinceId <= 0
        ? Task.FromResult<IReadOnlyList<GhnPlace>?>([])
        : CachedAsync($"ghn:wards:{provinceId}", () => LoadPlacesAsync(
            $"v3/master-data/ward/all-by-province-id?province_id={provinceId}", ct));

    /// <summary>Prices the parcel for one delivery ward. The server always calls this again when the order is created.</summary>
    public async Task<GhnFeeQuote> QuoteAsync(int provinceId, int wardId, string addressLine, long totalQuantity,
        CancellationToken ct)
    {
        if (!IsConfigured) return new("unconfigured");
        if (string.IsNullOrWhiteSpace(addressLine)) return new("incomplete");

        var provinces = await ProvincesAsync(ct);
        if (provinces is null) return new("error");
        var province = provinces.FirstOrDefault(item => item.Id == provinceId);
        if (province is null) return new("invalid-province");

        var wards = await WardsAsync(provinceId, ct);
        if (wards is null) return new("error");
        var ward = wards.FirstOrDefault(item => item.Id == wardId);
        if (ward is null) return new("invalid-ward", Province: province);

        var weight = (int)Math.Clamp(totalQuantity * options.GramsPerItem, options.MinimumWeightGrams, 1_600_000);
        var request = new GhnFeeRequest(weight < 20_000 ? 2 : 5, weight, true, ward.Id,
            $"{addressLine.Trim()}, {ward.Name}, {province.Name}");
        try
        {
            using var message = Authorized(HttpMethod.Post, "v2/shipping-order/fee");
            message.Content = JsonContent.Create(request);
            using var response = await http.SendAsync(message, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            var body = System.Text.Json.JsonSerializer.Deserialize<GhnResponse<GhnFeeData>>(text);
            if (!response.IsSuccessStatusCode || body?.Code != 200 || body.Data?.Total is not long total || total < 0)
            {
                LastError = $"HTTP {(int)response.StatusCode}: {(text.Length > 300 ? text[..300] : text)}";
                log.LogWarning("GHN fee request failed with HTTP {Status}: {Message}", (int)response.StatusCode, body?.Message);
                return new("error", Province: province, Ward: ward);
            }
            return new("resolved", total, province, ward);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
            && !ct.IsCancellationRequested)
        {
            LastError = exception.GetType().Name + ": " + exception.Message;
            log.LogWarning(exception, "GHN fee request could not be completed.");
            return new("error", Province: province, Ward: ward);
        }
    }

    public static string Describe(string status) => status switch
    {
        "unconfigured" => "Chưa cấu hình kết nối Giao Hàng Nhanh.",
        "incomplete" => "Nhập số nhà và tên đường để tính phí giao hàng.",
        "invalid-province" => "Chọn tỉnh/thành phố trong danh sách.",
        "invalid-ward" => "Chọn phường/xã thuộc tỉnh/thành phố đã chọn.",
        _ => "Chưa lấy được phí từ Giao Hàng Nhanh. Vui lòng thử lại sau ít phút."
    };

    private async Task<IReadOnlyList<GhnPlace>?> CachedAsync(string key, Func<Task<IReadOnlyList<GhnPlace>?>> load)
    {
        if (cache.TryGetValue(key, out IReadOnlyList<GhnPlace>? cached)) return cached;
        var places = await load();
        // A failed call is not cached, so the next request can try again.
        if (places is not null) cache.Set(key, places, PlacesLifetime);
        return places;
    }

    private async Task<IReadOnlyList<GhnPlace>?> LoadPlacesAsync(string path, CancellationToken ct)
    {
        if (!IsConfigured) return null;
        var places = new List<GhnPlace>();
        try
        {
            for (var offset = 0; offset < 10_000; offset += PageSize)
            {
                var separator = path.Contains('?') ? '&' : '?';
                using var message = Authorized(HttpMethod.Get, $"{path}{separator}offset={offset}&limit={PageSize}");
                using var response = await http.SendAsync(message, ct);
                var body = await response.Content.ReadFromJsonAsync<GhnResponse<List<GhnPlaceData>>>(ct);
                if (!response.IsSuccessStatusCode || body?.Code != 200)
                {
                    log.LogWarning("GHN address list {Path} failed with HTTP {Status}: {Message}", path,
                        (int)response.StatusCode, body?.Message);
                    return null;
                }
                var page = body.Data ?? [];
                // Status 2 is disabled and 10 is deleted in GHN master data.
                places.AddRange(page.Where(item => item.Status is not (2 or 10) && !string.IsNullOrWhiteSpace(item.Name))
                    .Select(item => new GhnPlace(item.Id, item.Name!.Trim())));
                if (page.Count < PageSize) break;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
            && !ct.IsCancellationRequested)
        {
            log.LogWarning(exception, "GHN address list {Path} could not be loaded.", path);
            return null;
        }
        return places.DistinctBy(item => item.Id)
            .OrderBy(item => item.Name, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("vi-VN"), false))
            .ToList();
    }

    private HttpRequestMessage Authorized(HttpMethod method, string path)
    {
        var message = new HttpRequestMessage(method, path);
        message.Headers.Add("Token", options.Token);
        message.Headers.Add("ShopId", options.ShopId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return message;
    }

    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        var baseUrl = configuration["Ghn:BaseUrl"] is { Length: > 0 } configured ? configured : new GhnOptions().BaseUrl;
        services.AddHttpClient<GhnShipping>(client =>
        {
            client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }

    private sealed record GhnResponse<T>([property: JsonPropertyName("code")] int Code,
        [property: JsonPropertyName("message")] string? Message, [property: JsonPropertyName("data")] T? Data);

    private sealed record GhnPlaceData([property: JsonPropertyName("_id")] int Id,
        [property: JsonPropertyName("name")] string? Name, [property: JsonPropertyName("status")] int Status);

    private sealed record GhnFeeData([property: JsonPropertyName("total")] long? Total);

    private sealed record GhnFeeRequest(
        [property: JsonPropertyName("service_type_id")] int ServiceTypeId,
        [property: JsonPropertyName("weight")] int Weight,
        [property: JsonPropertyName("is_new_to_address")] bool IsNewToAddress,
        [property: JsonPropertyName("to_ward_id_v2")] int ToWardIdV2,
        [property: JsonPropertyName("to_address_v2")] string ToAddressV2);
}

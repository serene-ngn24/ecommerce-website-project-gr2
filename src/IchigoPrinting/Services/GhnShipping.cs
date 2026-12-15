using System.Net.Http.Json;
using System.Text.Json;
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

public sealed record GhnShipment(bool Created, string? OrderCode = null, DateTime? ExpectedDelivery = null, string? Error = null);

public sealed class GhnShipping(HttpClient http, IMemoryCache cache, IConfiguration configuration, ILogger<GhnShipping> log,
    IHostEnvironment environment)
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

    /// <summary>
    /// GD7-03: public page where the customer follows the parcel. GHN test orders (dev gateway) are shown on
    /// tracking.ghn.dev, real orders on donhang.ghn.vn.
    /// </summary>
    public static string TrackingUrl(string? apiBaseUrl, string trackingCode) =>
        ((apiBaseUrl ?? new GhnOptions().BaseUrl).Contains("dev-online-gateway", StringComparison.OrdinalIgnoreCase)
            ? "https://tracking.ghn.dev" : "https://donhang.ghn.vn") + "/?order_code=" + Uri.EscapeDataString(trackingCode.Trim());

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
        if (MentionsOtherPlace(addressLine, province, ward, provinces)) return new("address-conflict", Province: province, Ward: ward);

        var weight = WeightFor(totalQuantity);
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

    private int WeightFor(long quantity) => (int)Math.Clamp(quantity * options.GramsPerItem, options.MinimumWeightGrams, 1_600_000);

    /// <summary>
    /// Creates the GHN shipping order when the batch has reached the Ho Chi Minh City warehouse. The shop pays GHN
    /// (the customer already paid the fee in the accepted quote), so no cash on delivery is collected.
    /// </summary>
    public async Task<GhnShipment> CreateShipmentAsync(string clientOrderCode, string name, string phone, string addressLine,
        string ward, string province, long quantity, string content, CancellationToken ct)
    {
        if (!IsConfigured) return new(false, Error: Describe("unconfigured"));
        var weight = WeightFor(quantity);
        var body = new Dictionary<string, object?>
        {
            ["client_order_code"] = clientOrderCode,
            ["to_name"] = name, ["to_phone"] = phone,
            ["to_address"] = $"{addressLine}, {ward}, {province}",
            ["to_ward_name"] = ward, ["to_province_name"] = province, ["is_new_to_address"] = true,
            ["payment_type_id"] = 1, ["required_note"] = "CHOXEMHANGKHONGTHU", ["cod_amount"] = 0,
            ["service_type_id"] = weight < 20_000 ? 2 : 5, ["content"] = content,
            ["weight"] = weight, ["length"] = 30, ["width"] = 25, ["height"] = 10
        };
        try
        {
            using var message = Authorized(HttpMethod.Post, "v2/shipping-order/create");
            message.Content = JsonContent.Create(body);
            using var response = await http.SendAsync(message, ct);
            var text = await response.Content.ReadAsStringAsync(ct);
            var parsed = System.Text.Json.JsonSerializer.Deserialize<GhnResponse<GhnCreatedData>>(text);
            if (!response.IsSuccessStatusCode || parsed?.Code != 200 || string.IsNullOrWhiteSpace(parsed.Data?.OrderCode))
            {
                LastError = $"HTTP {(int)response.StatusCode}: {(text.Length > 300 ? text[..300] : text)}";
                log.LogWarning("GHN create order failed with HTTP {Status}: {Message}", (int)response.StatusCode, parsed?.Message);
                return new(false, Error: parsed?.Message is { Length: > 0 } reason ? $"GHN từ chối tạo vận đơn: {reason}" : Describe("error"));
            }
            DateTime? expected = DateTime.TryParse(parsed.Data!.ExpectedDeliveryTime, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var when) ? when : null;
            return new(true, parsed.Data.OrderCode, expected);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
            && !ct.IsCancellationRequested)
        {
            log.LogWarning(exception, "GHN create order could not be completed.");
            return new(false, Error: Describe("error"));
        }
    }

    /// <summary>Current GHN status of a shipping order (for example delivering, delivered, return), or null on error.</summary>
    public async Task<string?> ShipmentStatusAsync(string orderCode, CancellationToken ct)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(orderCode)) return null;
        try
        {
            using var message = Authorized(HttpMethod.Post, "v2/shipping-order/detail");
            message.Content = JsonContent.Create(new Dictionary<string, string> { ["order_code"] = orderCode });
            using var response = await http.SendAsync(message, ct);
            var parsed = await response.Content.ReadFromJsonAsync<GhnResponse<GhnDetailData>>(ct);
            return response.IsSuccessStatusCode && parsed?.Code == 200 ? parsed.Data?.Status : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException
            && !ct.IsCancellationRequested)
        {
            log.LogWarning(exception, "GHN order detail could not be read.");
            return null;
        }
    }

    public static string Describe(string status) => status switch
    {
        "unconfigured" => "Chưa cấu hình kết nối Giao Hàng Nhanh.",
        "incomplete" => "Nhập số nhà và tên đường để tính phí giao hàng.",
        "invalid-province" => "Chọn tỉnh/thành phố trong danh sách.",
        "invalid-ward" => "Chọn phường/xã thuộc tỉnh/thành phố đã chọn.",
        "address-conflict" => "Địa chỉ nhận hàng đang ghi phường/xã hoặc tỉnh/thành khác với ô đã chọn. Chỉ ghi số nhà và tên đường, hoặc chọn lại cho đúng.",
        _ => "Chưa lấy được phí từ Giao Hàng Nhanh. Vui lòng thử lại sau ít phút."
    };

    // The street line must not name another ward or province than the ones selected, otherwise the parcel
    // would carry two different destinations. Only whole comma-separated parts are compared, so a street such as
    // "Nguyễn Huệ" is not mistaken for the province Huế.
    private static bool MentionsOtherPlace(string addressLine, GhnPlace province, GhnPlace ward, IReadOnlyList<GhnPlace> provinces)
    {
        var selectedProvince = Fold(province.Name);
        var selectedWard = Fold(ward.Name);
        foreach (var part in addressLine.Split(',').Select(Fold).Where(part => part.Length > 0))
        {
            var place = System.Text.RegularExpressions.Regex.Replace(part, @"^(tp|thanh pho|tinh)\s+", "");
            if (place != selectedProvince && provinces.Any(item => Fold(item.Name) == place)) return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(part, @"^(phuong|xa|dac khu|quan|huyen|thi xa|thi tran)\s") &&
                part != selectedWard) return true;
        }
        return false;
    }

    private static string Fold(string value)
    {
        var text = value.ToLowerInvariant().Replace('đ', 'd').Normalize(System.Text.NormalizationForm.FormD);
        var plain = new string(text.Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) !=
            System.Globalization.UnicodeCategory.NonSpacingMark).ToArray());
        return System.Text.RegularExpressions.Regex.Replace(plain.Replace(".", " "), @"\s+", " ").Trim();
    }

    private async Task<IReadOnlyList<GhnPlace>?> CachedAsync(string key, Func<Task<IReadOnlyList<GhnPlace>?>> load)
    {
        if (cache.TryGetValue(key, out IReadOnlyList<GhnPlace>? cached)) return cached;
        var file = Path.Combine(environment.ContentRootPath, "App_Data", "GhnCache", key.Replace(':', '-') + ".json");
        var places = await load();
        if (places is not null)
        {
            cache.Set(key, places, PlacesLifetime);
            // Kept on disk so customers can still pick an address (and get the fallback fee) while GHN is down.
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                await File.WriteAllTextAsync(file, System.Text.Json.JsonSerializer.Serialize(places));
            }
            catch (IOException exception) { log.LogWarning(exception, "Could not save the GHN address list cache."); }
            return places;
        }
        // A failed call is not cached in memory, so the next request can try GHN again.
        try
        {
            if (File.Exists(file))
                return System.Text.Json.JsonSerializer.Deserialize<List<GhnPlace>>(await File.ReadAllTextAsync(file));
        }
        catch (Exception exception) when (exception is IOException or System.Text.Json.JsonException) { }
        // Last resort: the GHN list shipped with the source (Data/ghn-places.json), so a machine without a GHN token
        // or without internet can still choose an address; the fee then uses the admin fallback fee.
        return await BundledAsync(key);
    }

    private static Dictionary<string, List<GhnPlace>>? bundled;

    private async Task<IReadOnlyList<GhnPlace>?> BundledAsync(string key)
    {
        if (bundled is null)
        {
            // Copied next to the app at build time, so it is found whichever folder "dotnet run" starts from.
            var path = new[] { AppContext.BaseDirectory, environment.ContentRootPath }
                .Select(root => Path.Combine(root, "Data", "ghn-places.json")).FirstOrDefault(File.Exists);
            if (path is null) return null;
            try
            {
                using var document = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(path));
                var lists = new Dictionary<string, List<GhnPlace>>
                {
                    ["ghn:provinces"] = document.RootElement.GetProperty("provinces").Deserialize<List<GhnPlace>>()!
                };
                foreach (var wards in document.RootElement.GetProperty("wards").EnumerateObject())
                    lists[$"ghn:wards:{wards.Name}"] = wards.Value.Deserialize<List<GhnPlace>>()!;
                bundled = lists;
            }
            catch (Exception exception) when (exception is IOException or System.Text.Json.JsonException or KeyNotFoundException)
            {
                log.LogWarning(exception, "Could not read the bundled GHN address list.");
                return null;
            }
        }
        return bundled.TryGetValue(key, out var places) ? places : null;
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

    private sealed record GhnCreatedData([property: JsonPropertyName("order_code")] string? OrderCode,
        [property: JsonPropertyName("expected_delivery_time")] string? ExpectedDeliveryTime);

    private sealed record GhnDetailData([property: JsonPropertyName("status")] string? Status);

    private sealed record GhnFeeRequest(
        [property: JsonPropertyName("service_type_id")] int ServiceTypeId,
        [property: JsonPropertyName("weight")] int Weight,
        [property: JsonPropertyName("is_new_to_address")] bool IsNewToAddress,
        [property: JsonPropertyName("to_ward_id_v2")] int ToWardIdV2,
        [property: JsonPropertyName("to_address_v2")] string ToAddressV2);
}

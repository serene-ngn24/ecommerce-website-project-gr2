using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using IchigoPrinting.Controllers;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var checks = new List<(string Name, bool Passed)>();
void Check(string name, bool passed)
{
    checks.Add((name, passed));
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
}

await using var connection = new SqliteConnection("Data Source=:memory:");
await connection.OpenAsync();
var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
await using var db = new AppDbContext(options);
await db.Database.MigrateAsync();

var now = DateTime.UtcNow;
db.Users.AddRange(
    new ApplicationUser { Id = "test-a", UserName = "test-a", NormalizedUserName = "TEST-A", Email = "a@example.test" },
    new ApplicationUser { Id = "test-b", UserName = "test-b", NormalizedUserName = "TEST-B", Email = "b@example.test" });
var sloganCategory = new Category { Name = "Slogan", Slug = "slogan", CreatedAt = now };
var fanCategory = new Category { Name = "Quạt", Slug = "quat", CreatedAt = now };
var photoCategory = new Category { Name = "Ảnh in", Slug = "anh-in", CreatedAt = now };
db.Categories.AddRange(sloganCategory, fanCategory, photoCategory);
Product Product(string slug, Category category, bool active = true) => new()
{
    Name = slug, Slug = slug, Description = slug, ImagePath = "images/product-1.jpg",
    Category = category, IsActive = active, CreatedAt = now
};
ProductOption Option(Product product, long price = 100_000, bool active = true) => new()
{
    Product = product, Size = "20 cm", Material = "Cotton", PrintSides = 1,
    ReferencePrice = price, IsActive = active, CreatedAt = now
};
var slogan = Product("slogan-print", sloganCategory);
var fan = Product("uchiwa", fanCategory);
var photo = Product("photocard", photoCategory);
var inactiveProduct = Product("old-fan", fanCategory, false);
var inactiveOptionProduct = Product("no-option", fanCategory);
db.ProductOptions.AddRange(Option(slogan), Option(fan, 90_000), Option(photo, 60_000),
    Option(inactiveProduct), Option(inactiveOptionProduct, active: false));
await db.SaveChangesAsync();
var sloganOption = await db.ProductOptions.SingleAsync(item => item.ProductId == slogan.Id);
var fanOption = await db.ProductOptions.SingleAsync(item => item.ProductId == fan.Id);
var inactiveOption = await db.ProductOptions.SingleAsync(item => item.ProductId == inactiveOptionProduct.Id);
db.ProductOptionPromotions.AddRange(
    new ProductOptionPromotion { ProductOptionId = sloganOption.Id, CampaignCode = "ACTIVE",
        PromotionPrice = 80_000, StartsAtUtc = now.AddDays(-1), EndsAtUtc = now.AddDays(1) },
    new ProductOptionPromotion { ProductOptionId = fanOption.Id, CampaignCode = "EXPIRED",
        PromotionPrice = 40_000, StartsAtUtc = now.AddDays(-2), EndsAtUtc = now.AddDays(-1) });
await db.SaveChangesAsync();

var service = new CartService(db, new ProductCatalog(db));
Check("empty cart", (await service.GetPageAsync("test-a", false, default)).Items.Count == 0);
var added = await service.AddAsync("test-a", new AddCartItemInput
    { ProductOptionId = sloganOption.Id, Quantity = 2, CustomerNote = "Front A" }, default);
Check("add active option", added.Status == CartChangeStatus.Success && added.CartItemId > 0);
var page = await service.GetPageAsync("test-a", false, default);
Check("show DB cart, option, note", page.Items.Count == 1 && page.Items[0].Size == "20 cm" &&
    page.Items[0].CustomerNote == "Front A");
Check("server price and active promotion", page.Items[0].CurrentUnitPrice == 80_000 &&
    page.Items[0].ReferenceUnitPrice == 100_000 && page.Subtotal == 160_000);
Check("badge sums quantity", await service.GetBadgeQuantityAsync("test-a", default) == 2);
Check("rule based suggestions and no cart products", page.Suggestions.Any(item => item.ProductId == fan.Id) &&
    page.Suggestions.All(item => item.ProductId != slogan.Id) && page.Suggestions.Count <= 4);
Check("inactive products/options excluded", page.Suggestions.All(item =>
    item.ProductId != inactiveProduct.Id && item.ProductId != inactiveOptionProduct.Id));
Check("expired promotion ignored", (await new ProductCatalog(db).GetOptionPricesAsync(fan.Id, default))
    .Single().CurrentPrice == 90_000);

var second = await service.AddAsync("test-a", new AddCartItemInput
    { ProductOptionId = sloganOption.Id, Quantity = 1, CustomerNote = "Front B" }, default);
Check("same option, different note stays separate", second.Status == CartChangeStatus.Success &&
    (await service.GetPageAsync("test-a", false, default)).Items.Count == 2);
db.DesignFiles.Add(new DesignFile
{
    CartItemId = second.CartItemId, Side = PrintSide.Front, VersionNumber = 1,
    OriginalFileName = "design-b.png", StorageKey = "test/storage-key-b", ContentType = "image/png",
    FileSize = 43, ContentHash = "test-hash-b", UploadedByUserId = "test-a",
    UploadedAt = now, CreatedAt = now, ReviewStatus = DesignReviewStatus.Pending
});
await db.SaveChangesAsync();
Check("bad quantity rejected", (await service.AddAsync("test-a", new AddCartItemInput
    { ProductOptionId = sloganOption.Id, Quantity = 0 }, default)).Status == CartChangeStatus.Invalid);
Check("oversized customer note rejected before persistence", (await service.AddAsync("test-a",
    new AddCartItemInput { ProductOptionId = sloganOption.Id, Quantity = 1,
        CustomerNote = new string('x', 2001) }, default)).Status == CartChangeStatus.Invalid);
Check("missing product option rejected", (await service.AddAsync("test-a", new AddCartItemInput
    { ProductOptionId = int.MaxValue, Quantity = 1 }, default)).Status == CartChangeStatus.NotFound);
Check("inactive option rejected", (await service.AddAsync("test-a", new AddCartItemInput
    { ProductOptionId = inactiveOption.Id, Quantity = 1 }, default)).Status == CartChangeStatus.Unavailable);
Check("other customer cannot read cart", (await service.GetPageAsync("test-b", false, default)).Items.Count == 0);

db.DesignFiles.Add(new DesignFile
{
    CartItemId = added.CartItemId, Side = PrintSide.Front, VersionNumber = 1,
    OriginalFileName = "design.png", StorageKey = "test/storage-key", ContentType = "image/png",
    FileSize = 42, ContentHash = "test-hash", UploadedByUserId = "test-a",
    UploadedAt = now, CreatedAt = now, ReviewStatus = DesignReviewStatus.Pending
});
await db.SaveChangesAsync();
Check("design metadata shown", (await service.GetPageAsync("test-a", false, default)).Items
    .Single(item => item.Id == added.CartItemId).DesignFiles.Count == 1);
Check("same option keeps separate design files", (await service.GetPageAsync("test-a", false, default)).Items
    .Single(item => item.Id == second.CartItemId).DesignFiles.Single().OriginalFileName == "design-b.png");
var oldToken = page.Items[0].ConcurrencyToken;
Check("other customer cannot update", (await service.UpdateQuantityAsync("test-b", added.CartItemId!.Value,
    3, oldToken, default)).Status == CartChangeStatus.NotFound);
Check("other customer cannot remove", (await service.RemoveAsync("test-b", added.CartItemId!.Value,
    oldToken, default)).Status == CartChangeStatus.NotFound);
Check("update quantity", (await service.UpdateQuantityAsync("test-a", added.CartItemId!.Value,
    3, oldToken, default)).Status == CartChangeStatus.Success &&
    await service.GetBadgeQuantityAsync("test-a", default) == 4);
Check("stale token rejected", (await service.UpdateQuantityAsync("test-a", added.CartItemId!.Value,
    7, oldToken, default)).Status == CartChangeStatus.Conflict);
var tokenBeforeConcurrentWrite = (await service.GetPageAsync("test-a", false, default)).Items
    .Single(item => item.Id == added.CartItemId).ConcurrencyToken;
await using (var concurrentDb = new AppDbContext(options))
{
    var concurrentItem = await concurrentDb.CartItems.SingleAsync(item => item.Id == added.CartItemId);
    concurrentItem.Quantity = 4;
    concurrentItem.ConcurrencyToken = Guid.NewGuid().ToString("N");
    await concurrentDb.SaveChangesAsync();
}
Check("concurrent DB write rejected", (await service.UpdateQuantityAsync("test-a", added.CartItemId!.Value,
    8, tokenBeforeConcurrentWrite, default)).Status == CartChangeStatus.Conflict);
db.ChangeTracker.Clear();
var currentToken = (await service.GetPageAsync("test-a", false, default)).Items
    .Single(item => item.Id == added.CartItemId).ConcurrencyToken;
Check("remove cart line", (await service.RemoveAsync("test-a", added.CartItemId!.Value,
    currentToken, default)).Status == CartChangeStatus.Success &&
    (await service.GetPageAsync("test-a", false, default)).Items.Count == 1);
Check("cascade removes only temporary file metadata", !await db.DesignFiles.AnyAsync(file => file.CartItemId == added.CartItemId));
Check("removing one line preserves other design", await db.DesignFiles.AnyAsync(file =>
    file.CartItemId == second.CartItemId && file.StorageKey == "test/storage-key-b"));
Check("client price has no input field", !typeof(AddCartItemInput).GetProperties()
    .Any(property => property.Name.Contains("Price", StringComparison.OrdinalIgnoreCase)));
var mutableFan = await db.ProductOptions.SingleAsync(item => item.Id == fanOption.Id);
mutableFan.ReferencePrice = 95_000;
await db.SaveChangesAsync();
Check("catalog price change reaches suggestions", (await service.GetPageAsync("test-a", false, default))
    .Suggestions.Single(item => item.ProductId == fan.Id).StartingPrice == 95_000);
mutableFan.IsActive = false;
await db.SaveChangesAsync();
Check("deactivated option disappears from suggestions", (await service.GetPageAsync("test-a", false, default))
    .Suggestions.All(item => item.ProductId != fan.Id));

var repository = new DirectoryInfo(AppContext.BaseDirectory);
while (repository is not null && !Directory.Exists(Path.Combine(repository.FullName,
           "src", "IchigoPrinting", "wwwroot"))) repository = repository.Parent;
if (repository is null) throw new InvalidOperationException("Cannot find repository web root for cart checks.");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    WebRootPath = Path.Combine(repository.FullName, "src", "IchigoPrinting", "wwwroot")
});
var testStorageRoot = Path.Combine(Path.GetTempPath(), "ichigo-cart-files-" + Guid.NewGuid().ToString("N"));
builder.Configuration["DesignStorage:Root"] = testStorageRoot;
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(CartController).Assembly);
builder.Services.AddAuthentication("Test").AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", null);
builder.Services.AddOrderNotifications();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddDbContext<AppDbContext>(settings => settings.UseSqlite(connection));
builder.Services.AddScoped<ProductCatalog>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<DesignStorage>();
builder.Services.AddScoped<CartDesignService>();
builder.Services.AddSingleton<CartAddRegistry>();
var app = builder.Build();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/test-login/{id}", (HttpContext context, string id) =>
{
    if (id is not ("test-a" or "test-b")) return Results.NotFound();
    context.Response.Cookies.Append("TestUser", id, new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax });
    return Results.Redirect("/Cart");
});
app.MapGet("/test-token", (HttpContext context, IAntiforgery antiforgery) =>
    antiforgery.GetAndStoreTokens(context).RequestToken ?? "");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
await app.StartAsync();
try
{
    var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!
        .Addresses.Single();
    using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(address) };
    using var guest = await client.GetAsync("/Cart");
    Check("guest cannot read another cart over HTTP", guest.StatusCode == HttpStatusCode.Unauthorized);
    using var getA = new HttpRequestMessage(HttpMethod.Get, "/Cart");
    getA.Headers.Add("X-Test-User", "test-a");
    using var responseA = await client.SendAsync(getA);
    var htmlA = await responseA.Content.ReadAsStringAsync();
    Check("authenticated cart Razor renders DB data", responseA.StatusCode == HttpStatusCode.OK &&
        htmlA.Contains("Front B") && !htmlA.Contains("Front A"));
    var token = Regex.Match(htmlA, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
    Check("Razor supplies antiforgery token", !string.IsNullOrEmpty(token));
    using var getB = new HttpRequestMessage(HttpMethod.Get, "/Cart");
    getB.Headers.Add("X-Test-User", "test-b");
    using var responseB = await client.SendAsync(getB);
    var htmlB = await responseB.Content.ReadAsStringAsync();
    using var getTokenB = new HttpRequestMessage(HttpMethod.Get, "/test-token");
    getTokenB.Headers.Add("X-Test-User", "test-b");
    using var tokenResponseB = await client.SendAsync(getTokenB);
    var tokenB = await tokenResponseB.Content.ReadAsStringAsync();
    Check("second customer sees empty state", responseB.StatusCode == HttpStatusCode.OK &&
        htmlB.Contains("Giỏ hàng đang trống") && !htmlB.Contains("Front B"));
    using var noCsrf = new HttpRequestMessage(HttpMethod.Post, "/Cart/Add")
    {
        Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["ProductOptionId"] = sloganOption.Id.ToString(), ["Quantity"] = "1"
        })
    };
    noCsrf.Headers.Add("X-Test-User", "test-a");
    using var csrfResponse = await client.SendAsync(noCsrf);
    Check("POST without antiforgery token rejected", csrfResponse.StatusCode == HttpStatusCode.BadRequest &&
        await service.GetBadgeQuantityAsync("test-a", default) == 1);
    using var invalidCsrf = new HttpRequestMessage(HttpMethod.Post, "/Cart/Add")
    {
        Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = "tampered", ["ProductOptionId"] = sloganOption.Id.ToString(),
            ["Quantity"] = "1"
        })
    };
    invalidCsrf.Headers.Add("X-Test-User", "test-a");
    using var invalidCsrfResponse = await client.SendAsync(invalidCsrf);
    Check("tampered antiforgery token rejected", invalidCsrfResponse.StatusCode == HttpStatusCode.BadRequest &&
        await service.GetBadgeQuantityAsync("test-a", default) == 1);
    using var tamperedOption = new HttpRequestMessage(HttpMethod.Post, "/Cart/Add")
    {
        Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["ProductOptionId"] = int.MaxValue.ToString(),
            ["Quantity"] = "1"
        })
    };
    tamperedOption.Headers.Add("X-Test-User", "test-a");
    using var tamperedOptionResponse = await client.SendAsync(tamperedOption);
    Check("tampered option ID cannot add cart line", tamperedOptionResponse.StatusCode == HttpStatusCode.Redirect &&
        await service.GetBadgeQuantityAsync("test-a", default) == 1);
    using var validAdd = new HttpRequestMessage(HttpMethod.Post, "/Cart/Add")
    {
        Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["ProductOptionId"] = sloganOption.Id.ToString(),
            ["Quantity"] = "2", ["UnitPrice"] = "1", ["UserId"] = "test-b"
        })
    };
    validAdd.Headers.Add("X-Test-User", "test-a");
    using var validResponse = await client.SendAsync(validAdd);
    Check("valid POST adds to authenticated user and ignores client price/user", validResponse.StatusCode ==
        HttpStatusCode.Redirect && await service.GetBadgeQuantityAsync("test-a", default) == 3 &&
        await service.GetBadgeQuantityAsync("test-b", default) == 0);
    using var refreshA = new HttpRequestMessage(HttpMethod.Get, "/Cart");
    refreshA.Headers.Add("X-Test-User", "test-a");
    using var refreshedResponse = await client.SendAsync(refreshA);
    var refreshedHtml = await refreshedResponse.Content.ReadAsStringAsync();
    Check("header badge refreshes from DB", refreshedHtml.Contains("data-cart-count>3</span>") &&
        !refreshedHtml.Contains("data-cart-count hidden"));
    var latest = (await service.GetPageAsync("test-a", false, default)).Items.Last();
    using var foreignUpdate = new HttpRequestMessage(HttpMethod.Post, "/Cart/UpdateQuantity")
    {
        Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = tokenB, ["CartItemId"] = latest.Id.ToString(),
            ["Quantity"] = "9", ["ConcurrencyToken"] = latest.ConcurrencyToken
        })
    };
    foreignUpdate.Headers.Add("X-Test-User", "test-b");
    using var foreignResponse = await client.SendAsync(foreignUpdate);
    Check("foreign HTTP update blocked", foreignResponse.StatusCode == HttpStatusCode.NotFound &&
        await service.GetBadgeQuantityAsync("test-a", default) == 3);
    // Contract regression: browser upload must reach Upload and preserve the exact CartItem.
    var browserLine = await service.AddAsync("test-a", new AddCartItemInput
        { ProductOptionId = sloganOption.Id, Quantity = 2 }, default);
    var browserId = browserLine.CartItemId!.Value;
    var browserToken = (await service.GetPageAsync("test-a", false, default)).Items
        .Single(item => item.Id == browserId).ConcurrencyToken;
    var browserPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/l6cAAAAASUVORK5CYII=");
    using var uploadBody = new MultipartFormDataContent();
    uploadBody.Add(new StringContent(token), "__RequestVerificationToken");
    uploadBody.Add(new StringContent(browserId.ToString()), "cartItemId");
    uploadBody.Add(new StringContent(((int)PrintSide.Front).ToString()), "side");
    uploadBody.Add(new StringContent(browserToken), "concurrencyToken");
    var browserFile = new ByteArrayContent(browserPng);
    browserFile.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    uploadBody.Add(browserFile, "file", "browser.png");
    using var browserUpload = new HttpRequestMessage(HttpMethod.Post, "/Cart/Upload") { Content = uploadBody };
    browserUpload.Headers.Add("X-Test-User", "test-a");
    browserUpload.Headers.Add("X-Requested-With", "XMLHttpRequest");
    using var uploadResponse = await client.SendAsync(browserUpload);
    var uploadJson = await uploadResponse.Content.ReadAsStringAsync();
    var persistedLine = await db.CartItems.AsNoTracking().SingleOrDefaultAsync(item => item.Id == browserId);
    using var uploadParsed = JsonDocument.Parse(uploadJson);
    Check("BUG-01 multipart Upload preserves same CartItem and quantity",
        uploadResponse.StatusCode == HttpStatusCode.OK &&
        uploadParsed.RootElement.GetProperty("message").GetString() == "Đã tải thiết kế lên." &&
        persistedLine is not null && persistedLine.Quantity == 2 &&
        persistedLine.ProductOptionId == sloganOption.Id &&
        await db.DesignFiles.AnyAsync(file => file.CartItemId == browserId && file.Side == PrintSide.Front));

    // Catalog AJAX must return one exact unpersonalized CartItem and a server-owned badge state.
    var requestId = Guid.NewGuid();
    var quickOption = sloganOption;
    async Task<(HttpStatusCode Status, string Body)> QuickAdd()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Cart/Add")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token, ["ProductOptionId"] = quickOption.Id.ToString(),
                ["Quantity"] = "2", ["addRequestId"] = requestId.ToString()
            })
        };
        request.Headers.Add("X-Test-User", "test-a");
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");
        using var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
    var countBeforeQuick = await db.CartItems.CountAsync(item => item.UserId == "test-a");
    var quick = await QuickAdd();
    using var quickJson = JsonDocument.Parse(quick.Body);
    var quickId = quickJson.RootElement.GetProperty("cartItemId").GetInt32();
    Check("Quick Add returns exact ID and authoritative state", quick.Status == HttpStatusCode.OK &&
        quickJson.RootElement.GetProperty("state").GetProperty("items").EnumerateArray()
            .Any(item => item.GetProperty("id").GetInt32() == quickId &&
                item.GetProperty("optionId").GetInt32() == quickOption.Id &&
                !item.GetProperty("hasDesign").GetBoolean() && !item.GetProperty("hasNote").GetBoolean()) &&
        await db.CartItems.CountAsync(item => item.UserId == "test-a") == countBeforeQuick + 1);
    var replay = await QuickAdd();
    using var replayJson = JsonDocument.Parse(replay.Body);
    Check("Quick Add replay key does not create duplicate CartItem", replay.Status == HttpStatusCode.OK &&
        replayJson.RootElement.GetProperty("cartItemId").GetInt32() == quickId &&
        await db.CartItems.CountAsync(item => item.UserId == "test-a") == countBeforeQuick + 1);
    Check("Quick Add leaves personalized same-option lines untouched",
        await db.DesignFiles.AnyAsync(file => file.CartItemId == second.CartItemId) &&
        await db.CartItems.AnyAsync(item => item.Id == second.CartItemId && item.CustomerNote == "Front B"));

    // Upload checks run against the same MVC service and private test storage used by HTTP.
    using (var scope = app.Services.CreateScope())
    {
        var uploads = scope.ServiceProvider.GetRequiredService<CartDesignService>();
        var storage = scope.ServiceProvider.GetRequiredService<DesignStorage>();
        var line = await service.AddAsync("test-a", new AddCartItemInput
            { ProductOptionId = sloganOption.Id, Quantity = 1 }, default);
        var lineId = line.CartItemId!.Value;
        var lineToken = (await service.GetPageAsync("test-a", false, default)).Items
            .Single(item => item.Id == lineId).ConcurrencyToken;
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/l6cAAAAASUVORK5CYII=");
        Microsoft.AspNetCore.Http.IFormFile FileOf(byte[] bytes, string name) =>
            new Microsoft.AspNetCore.Http.FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
        Check("foreign customer cannot upload", (await uploads.UploadAsync("test-b", lineId,
            PrintSide.Front, lineToken, FileOf(png, "owner.png"), default)).Status == DesignUploadStatus.NotFound);
        Check("wrong print side blocked", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Back, lineToken, FileOf(png, "back.png"), default)).Status == DesignUploadStatus.Invalid);
        Check("invalid extension blocked", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, lineToken, FileOf(png, "wrong.txt"), default)).Status == DesignUploadStatus.Invalid);
        Check("fake PNG signature blocked", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, lineToken, FileOf(new byte[16], "fake.png"), default)).Status == DesignUploadStatus.Invalid);
        var oversize = new Microsoft.AspNetCore.Http.FormFile(new MemoryStream(new byte[1]), 0,
            DesignStorage.MaximumFileBytes + 1, "file", "large.png");
        Check("over 20 MiB rejected before write", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, lineToken, oversize, default)).Status == DesignUploadStatus.Invalid);
        Check("valid PNG upload persists metadata and file", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, lineToken, FileOf(png, "first.png"), default)).Status == DesignUploadStatus.Saved);
        var firstFile = await db.DesignFiles.AsNoTracking().SingleAsync(file => file.CartItemId == lineId);
        var firstPath = storage.ResolvePath(firstFile.StorageKey)!;
        Check("stored file matches SHA-256", File.Exists(firstPath) && await storage.VerifyAsync(firstFile, default));
        Check("stale upload token rejected", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, lineToken, FileOf(png, "stale.png"), default)).Status == DesignUploadStatus.Conflict);
        db.ChangeTracker.Clear();
        var freshToken = (await service.GetPageAsync("test-a", false, default)).Items
            .Single(item => item.Id == lineId).ConcurrencyToken;
        Check("replace upload succeeds", (await uploads.UploadAsync("test-a", lineId,
            PrintSide.Front, freshToken, FileOf(png, "second.png"), default)).Status == DesignUploadStatus.Saved);
        var secondFile = await db.DesignFiles.AsNoTracking().SingleAsync(file => file.CartItemId == lineId);
        var secondPath = storage.ResolvePath(secondFile.StorageKey)!;
        Check("replace cleans old unreferenced file", !File.Exists(firstPath) && File.Exists(secondPath) &&
            secondFile.OriginalFileName == "second.png" && secondFile.VersionNumber == 2);
        using var ownerDownload = new HttpRequestMessage(HttpMethod.Get, $"/DesignFiles/Download/{secondFile.Id}");
        ownerDownload.Headers.Add("X-Test-User", "test-a");
        using var ownerDownloadResult = await client.SendAsync(ownerDownload);
        Check("owner can download private file", ownerDownloadResult.StatusCode == HttpStatusCode.OK &&
            (await ownerDownloadResult.Content.ReadAsByteArrayAsync()).SequenceEqual(png));
        using var foreignDownload = new HttpRequestMessage(HttpMethod.Get, $"/DesignFiles/Download/{secondFile.Id}");
        foreignDownload.Headers.Add("X-Test-User", "test-b");
        using var foreignDownloadResult = await client.SendAsync(foreignDownload);
        Check("foreign customer cannot download private file", foreignDownloadResult.StatusCode == HttpStatusCode.NotFound);
        await File.WriteAllBytesAsync(secondPath, new byte[png.Length]);
        Check("changed physical bytes fail hash verification", !await storage.VerifyAsync(secondFile, default));
        await File.WriteAllBytesAsync(secondPath, png);
        db.ChangeTracker.Clear();
        var removeToken = (await service.GetPageAsync("test-a", false, default)).Items
            .Single(item => item.Id == lineId).ConcurrencyToken;
        var cleanupService = new CartService(db, new ProductCatalog(db), storage);
        Check("remove cleans unreferenced physical file", (await cleanupService.RemoveAsync("test-a", lineId,
            removeToken, default)).Status == CartChangeStatus.Success && !File.Exists(secondPath));
        var capLine = await service.AddAsync("test-a", new AddCartItemInput { ProductOptionId = sloganOption.Id, Quantity = 1 }, default);
        db.DesignFiles.Add(new DesignFile { CartItemId = capLine.CartItemId, Side = PrintSide.Front,
            VersionNumber = 1, OriginalFileName = "cap.png", StorageKey = "fixture-cap.png",
            ContentType = "image/png", FileSize = DesignStorage.MaximumCartBytes,
            ContentHash = new string('0', 64), UploadedByUserId = "test-a", UploadedAt = now,
            CreatedAt = now, ReviewStatus = DesignReviewStatus.Pending });
        await db.SaveChangesAsync();
        var capTarget = await service.AddAsync("test-a", new AddCartItemInput { ProductOptionId = sloganOption.Id, Quantity = 1 }, default);
        var capToken = (await service.GetPageAsync("test-a", false, default)).Items
            .Single(item => item.Id == capTarget.CartItemId).ConcurrencyToken;
        Check("cart total over 120 MiB rejected", (await uploads.UploadAsync("test-a", capTarget.CartItemId!.Value,
            PrintSide.Front, capToken, FileOf(png, "extra.png"), default)).Status == DesignUploadStatus.Invalid);
    }
    if (args.Contains("--preview", StringComparer.Ordinal))
    {
        Console.WriteLine($"Preview Customer A: {address}/test-login/test-a");
        Console.WriteLine($"Preview Customer B: {address}/test-login/test-b");
        Console.WriteLine("Press Ctrl+C to stop this isolated in-memory test host.");
        await app.WaitForShutdownAsync();
    }
}
finally
{
    await app.StopAsync();
    await app.DisposeAsync();
    if (testStorageRoot.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase) &&
        Directory.Exists(testStorageRoot)) Directory.Delete(testStorageRoot, recursive: true);
}

Console.WriteLine($"{checks.Count(item => item.Passed)}/{checks.Count} checks passed");
Environment.ExitCode = checks.All(item => item.Passed) ? 0 : 1;

public sealed class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Test-User"].ToString();
        if (string.IsNullOrEmpty(userId)) userId = Request.Cookies["TestUser"];
        if (userId is not ("test-a" or "test-b")) return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, "Customer")], "Test");
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
    }
}

using Microsoft.AspNetCore.HttpOverrides;
using IchigoPrinting.Controllers;
using IchigoPrinting.Data;
using IchigoPrinting.Hubs;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var seedDemo = args is ["--seed-demo"];
var resetDemoPassword = args.Length == 2 && args[0] == "--reset-demo-password";
var importBlog = args is ["--import-blog", _];
var builder = WebApplication.CreateBuilder(seedDemo || resetDemoPassword || importBlog ? [] : args);
if (builder.Environment.IsDevelopment())
{
    // Avoid the Windows Event Log provider in local development environments where
    // the process does not have permission to write to the machine event log.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
}
if (importBlog)
{
    BlogPosts.Import(args[1], builder.Environment.ContentRootPath, Console.Out);
    return;
}

builder.Services.AddControllersWithViews(options =>
{
    // Thông báo kiểm tra dữ liệu và lỗi đọc dữ liệu gửi lên bằng tiếng Việt, thay cho câu mặc định tiếng Anh.
    options.ModelMetadataDetailsProviders.Add(new VietnameseValidationMetadataProvider());
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueIsInvalidAccessor(_ => "Giá trị không hợp lệ.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "Giá trị không hợp lệ.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "Giá trị không hợp lệ.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "Giá trị không hợp lệ.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
    messages.SetValueMustNotBeNullAccessor(_ => "Vui lòng nhập thông tin này.");
    messages.SetMissingBindRequiredValueAccessor(_ => "Thiếu thông tin bắt buộc.");
    messages.SetMissingKeyOrValueAccessor(() => "Thiếu thông tin bắt buộc.");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
    messages.SetValueMustBeANumberAccessor(_ => "Vui lòng nhập số.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Vui lòng nhập số.");
});
builder.Services.AddLiveChat();
builder.Services.AddScoped<ProductCatalog>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
GhnShipping.Register(builder.Services, builder.Configuration);
builder.Services.AddScoped<ShippingPricing>();
builder.Services.AddScoped<CarrierShipments>();
builder.Services.AddHostedService<CarrierTrackingSync>();
builder.Services.AddScoped<OrderShippingChanges>();
builder.Services.AddScoped<HomeHighlights>();
builder.Services.AddScoped<ProductReviewReader>();
builder.Services.AddScoped<ProductReviews>();
builder.Services.AddScoped<CustomerOrders>();
builder.Services.Configure<MoMoOptions>(builder.Configuration.GetSection("MoMo"));
builder.Services.AddHttpClient<MoMoPaymentService>(client => client.Timeout = TimeSpan.FromSeconds(35));
builder.Services.Configure<VnPayOptions>(builder.Configuration.GetSection("VnPay"));
builder.Services.AddHttpClient<VnPayPaymentService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    // VNPay's firewall answers 403 with an HTML page to requests that carry no User-Agent (HttpClient's default).
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; IchigoPrinting/1.0)");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
});
builder.Services.AddScoped<DesignStorage>();
builder.Services.AddScoped<CartDesignService>();
builder.Services.AddScoped<DesignRevisions>();
builder.Services.AddSingleton<CartAddRegistry>();
builder.Services.AddScoped<QuoteVouchers>();
builder.Services.AddScoped<QuotationService>();
builder.Services.AddScoped<StaffOrderQueries>();
builder.Services.AddScoped<OrderProgressService>();
builder.Services.AddScoped<PreOrderBatchService>();
builder.Services.AddScoped<CustomerAccount>();
builder.Services.AddSingleton<BlogPosts>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ProductImages>();
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(
    builder.Configuration.GetConnectionString("IchigoPrinting")));
if (builder.Environment.IsDevelopment())
{
    var keyDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtectionKeys");
    Directory.CreateDirectory(keyDirectory);
    builder.Services.AddDataProtection()
        .SetApplicationName("IchigoPrinting")
        .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
}
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
    })
    .AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});
builder.Services.AddOrderNotifications();
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // Use V2.2's seven-table Identity baseline, without the Version3 passkey table.
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
        options.Stores.MaxLengthForKeys = 128;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
// Password reset links (Quên mật khẩu) expire after two hours.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));
MailWorker.Register(builder.Services, builder.Configuration);

var app = builder.Build();

if (seedDemo)
{
    await DemoData.SeedAsync(app);
    return;
}

if (resetDemoPassword)
{
    await DemoData.ResetDemoPasswordAsync(app, args[1]);
    return;
}

// Behind a TLS proxy or tunnel (hosting, cloudflared, ngrok) the app sees plain HTTP. Trust X-Forwarded-* only from
// the default known proxies (loopback), so redirects and generated links keep https and clients cannot spoof them.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
// Basic response hardening for every page: no framing by other sites (clickjacking), no MIME sniffing,
// and no full URLs (order ids, payment references) leaked to other sites through the Referer header.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XFrameOptions = "SAMEORIGIN";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.MapStaticAssets();

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(AppContext.BaseDirectory, "Prototype")),
    RequestPath = "/ecommerce-project"
});

var productImages = app.Services.GetRequiredService<ProductImages>();
Directory.CreateDirectory(productImages.DirectoryPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(productImages.DirectoryPath),
    RequestPath = "/" + ProductImages.PublicPath,
    ContentTypeProvider = new FileExtensionContentTypeProvider(new Dictionary<string, string>
    {
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png"
    }),
    OnPrepareResponse = context => context.Context.Response.Headers.XContentTypeOptions = "nosniff"
});

app.MapLegacyCatalog();

// Identity cookies protect the account, customer order, admin and staff routes.
var authentication = app.Services.GetService<IAuthenticationSchemeProvider>();
if (authentication is not null && await authentication.GetDefaultAuthenticateSchemeAsync() is not null &&
    await authentication.GetDefaultChallengeSchemeAsync() is not null)
{
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapStaffChat();
    app.MapAreaControllerRoute("staff-orders", "Staff", "Staff/{controller=Orders}/{action=Index}/{id?}");
    app.MapAreaControllerRoute("admin-catalog", "Admin", "Admin/{controller=Products}/{action=Index}/{id?}");
    app.MapAreaControllerRoute("customer-orders", "Customer", "Customer/{controller=Orders}/{action=Index}/{id?}");
    app.MapAreaControllerRoute("product-review-submit", "Customer", "ProductReviews/Submit",
        defaults: new { controller = "ProductReviews", action = "Submit" });
}

app.MapLiveChat();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

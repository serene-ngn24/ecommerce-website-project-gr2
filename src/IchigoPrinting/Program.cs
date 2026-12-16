using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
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
var seedBlog = args is ["--seed-blog"];
var builder = WebApplication.CreateBuilder(seedDemo || resetDemoPassword || importBlog || seedBlog ? [] : args);
if (builder.Environment.IsDevelopment())
{
    // Avoid the Windows Event Log provider in local development environments where
    // the process does not have permission to write to the machine event log.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole();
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
builder.Services.AddScoped<ProductReviews>();
builder.Services.AddScoped<CustomerOrders>();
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
builder.Services.AddScoped<BlogPosts>();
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

// GD7-03: limits on endpoints that can be used to guess values (voucher codes, pickup codes) or to flood
// the order flow. Counted per signed-in account, or per IP address for guests.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Bạn thao tác quá nhanh. Vui lòng thử lại sau một phút.", token);
    };
    static string Partition(HttpContext context) =>
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    void Window(string name, int permits) => options.AddPolicy(name, context =>
        RateLimitPartition.GetFixedWindowLimiter(Partition(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
    Window("voucher", 15);   // checking or applying voucher codes
    Window("order-write", 20); // add to cart, send a print request
    Window("pickup", 10);    // staff entering a 6-digit pickup code
});

var app = builder.Build();

if (seedBlog || importBlog)
{
    await using var scope = app.Services.CreateAsyncScope();
    var blogs = scope.ServiceProvider.GetRequiredService<BlogPosts>();
    if (seedBlog) await blogs.SeedLegacyAsync(Console.Out);
    else await blogs.ImportAsync(args[1], Console.Out);
    return;
}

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
if (!app.Environment.IsDevelopment())
{
    // A friendly page instead of an empty 500, without stack traces; browsers keep to HTTPS once they saw it.
    app.UseExceptionHandler(error => error.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync("<!DOCTYPE html><html lang=\"vi\"><meta charset=\"utf-8\"><title>Ichigo Printing</title>" +
            "<body style=\"font-family:system-ui;max-width:560px;margin:80px auto;padding:0 20px;color:#2a1e21\">" +
            "<h1>Có lỗi xảy ra</h1><p>Hệ thống chưa xử lý được yêu cầu. Bạn thử lại sau ít phút hoặc nhắn Ichigo để được hỗ trợ.</p>" +
            "<p><a href=\"/\" style=\"color:#991f37\">Về trang chủ</a></p></body></html>");
    }));
    app.UseHsts();
}

// Basic response hardening for every page: no framing by other sites (clickjacking), no MIME sniffing,
// and no full URLs (order ids, payment references) leaked to other sites through the Referer header.
// GD7-03: a Content-Security-Policy so injected script cannot run even if some text escaped encoding. The site has
// no inline scripts; styles allow inline attributes; forms may only post to the site and to the VNPay gateway.
var contentSecurityPolicy = string.Join("; ",
    "default-src 'self'", "script-src 'self'", "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
    "font-src 'self' https://fonts.gstatic.com data:", "img-src 'self' data: blob:",
    "connect-src 'self' blob:" + (app.Environment.IsDevelopment() ? " ws: wss:" : ""),
    "frame-ancestors 'self'", "base-uri 'self'", "object-src 'none'",
    "form-action 'self' https://sandbox.vnpayment.vn https://sandbox.vnpaytest.vn https://pay.vnpay.vn");
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XFrameOptions = "SAMEORIGIN";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    // The old static prototype under /ecommerce-project keeps its own inline scripts.
    if (!context.Request.Path.StartsWithSegments("/ecommerce-project"))
        headers.ContentSecurityPolicy = contentSecurityPolicy;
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
    app.UseRateLimiter();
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

using IchigoPrinting.Data;
using IchigoPrinting.Hubs;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var seedDemo = args is ["--seed-demo"];
var importBlog = args is ["--import-blog", _];
var builder = WebApplication.CreateBuilder(seedDemo || importBlog ? [] : args);
if (importBlog)
{
    BlogPosts.Import(args[1], builder.Environment.ContentRootPath, Console.Out);
    return;
}

builder.Services.AddControllersWithViews();
builder.Services.AddLiveChat();
builder.Services.AddScoped<ProductCatalog>();
builder.Services.AddScoped<ProductReviewReader>();
builder.Services.AddScoped<ProductReviews>();
builder.Services.AddScoped<QuoteVouchers>();
builder.Services.AddSingleton<BlogPosts>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ProductImages>();
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(
    builder.Configuration.GetConnectionString("IchigoPrinting")));
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // Use V2.2's seven-table Identity baseline, without the Version3 passkey table.
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
        options.Stores.MaxLengthForKeys = 128;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();

var app = builder.Build();

if (seedDemo)
{
    await DemoData.SeedAsync(app);
    return;
}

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

app.MapGet("/ecommerce-project/index.html", () => Results.LocalRedirect("~/"));

// GD5-05 supplies the authentication scheme for the Admin area and review submission.
var authentication = app.Services.GetService<IAuthenticationSchemeProvider>();
if (authentication is not null && await authentication.GetDefaultAuthenticateSchemeAsync() is not null &&
    await authentication.GetDefaultChallengeSchemeAsync() is not null)
{
    app.UseAuthentication();
    app.MapStaffChat();
    app.MapAreaControllerRoute("admin-catalog", "Admin", "Admin/{controller=Products}/{action=Index}/{id?}");
    app.MapAreaControllerRoute("product-review-submit", "Customer", "ProductReviews/Submit",
        defaults: new { controller = "ProductReviews", action = "Submit" });
}

app.MapLiveChat();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

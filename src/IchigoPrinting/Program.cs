using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var seedDemo = args is ["--seed-demo"];
var builder = WebApplication.CreateBuilder(seedDemo ? [] : args);

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<ProductCatalog>();
builder.Services.AddScoped<ProductReviewReader>();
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

// Home links in the remaining prototype pages return to the MVC homepage.
app.MapGet("/ecommerce-project/index.html", () => Results.LocalRedirect("~/"));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

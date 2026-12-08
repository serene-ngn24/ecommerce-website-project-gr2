using IchigoPrinting.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

internal static class DemoData
{
    private static readonly (string Slug, string Name)[] CategorySeeds =
    [
        ("slogan", "Slogan"),
        ("quat", "Quạt"),
        ("huy-hieu", "Huy hiệu"),
        ("anh-in", "Ảnh in"),
        ("phu-kien-mica", "Phụ kiện mica")
    ];

    private static readonly ProductSeed[] ProductSeeds =
    [
        new("fabric-slogan", "Fabric Slogan", "slogan", "Slogan vải in theo thiết kế riêng", 1,
            [new("20 × 60 cm", "Microfiber", 1, 120_000),
             new("20 × 60 cm", "Microfiber", 2, 150_000),
             new("30 × 70 cm", "Microfiber", 2, 180_000)]),
        new("custom-printed-slogan", "Custom Printed Slogan", "slogan", "Slogan in theo mẫu cá nhân hóa", 2,
            [new("20 × 100 cm", "Cotton", 1, 150_000)]),
        new("uchiwa-fan", "Uchiwa Fan", "quat", "Quạt cầm tay in hình thần tượng", 3,
            [new("30 cm", "PVC", 1, 85_000), new("30 cm", "PVC", 2, 110_000)]),
        new("custom-badge", "Custom Badge", "huy-hieu", "Huy hiệu in hình theo yêu cầu", 4,
            [new("44 mm", "Kim loại", 1, 45_000)]),
        new("photocard-set", "Photocard Set", "anh-in", "Bộ ảnh photocard cá nhân hóa", 5,
            [new("55 × 85 mm", "Giấy couche", 2, 60_000)]),
        new("photo-print-postcard", "Photo Print / Postcard", "anh-in", "Ảnh in và postcard lưu niệm", 6,
            [new("A6", "Giấy couche", 1, 50_000)]),
        new("acrylic-standee", "Acrylic Standee", "phu-kien-mica", "Standee mica in hình cá nhân hóa", 7,
            [new("10 cm", "Mica", 1, 130_000)]),
        new("acrylic-keychain", "Acrylic Keychain", "phu-kien-mica", "Móc khóa mica theo thiết kế riêng", 8,
            [new("5 cm", "Mica", 1, 75_000)])
    ];

    internal static int? GetPrototypeProductId(string slug) =>
        ProductSeeds.FirstOrDefault(product => product.Slug == slug)?.PrototypeId;

    internal static string? GetPrototypeProductSlug(int id) =>
        ProductSeeds.FirstOrDefault(product => product.PrototypeId == id)?.Slug;

    public static async Task SeedAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException("Demo data can only be seeded in Development.");
        }

        var password = app.Configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set DemoData__Password before seeding demo accounts.");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
        {
            throw new InvalidOperationException("Apply the database migrations before seeding demo data.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        await SeedCatalogAsync(db, DateTime.UtcNow);
        await SeedAccountsAsync(scope.ServiceProvider, password);
        await transaction.CommitAsync();
        app.Logger.LogInformation("Demo catalog, shipping fees and accounts are ready.");
    }

    private static async Task SeedCatalogAsync(AppDbContext db, DateTime now)
    {
        var categories = await db.Categories.ToDictionaryAsync(category => category.Slug);
        foreach (var (slug, name) in CategorySeeds)
        {
            if (!categories.ContainsKey(slug))
            {
                var category = new Category { Name = name, Slug = slug, CreatedAt = now };
                db.Categories.Add(category);
                categories.Add(slug, category);
            }
        }

        var products = await db.Products.Include(product => product.Options).ToDictionaryAsync(product => product.Slug);
        foreach (var seed in ProductSeeds)
        {
            if (!products.TryGetValue(seed.Slug, out var product))
            {
                product = new Product
                {
                    Slug = seed.Slug,
                    Name = seed.Name,
                    Description = seed.Description,
                    ImagePath = $"images/product-{seed.PrototypeId}.jpg",
                    Category = categories[seed.CategorySlug],
                    IsFeatured = seed.PrototypeId <= 4,
                    CreatedAt = now
                };
                db.Products.Add(product);
            }

            foreach (var option in seed.Options)
            {
                if (!product.Options.Any(existing => existing.Size == option.Size &&
                    existing.Material == option.Material && existing.PrintSides == option.PrintSides))
                {
                    product.Options.Add(new ProductOption
                    {
                        Size = option.Size, Material = option.Material, PrintSides = option.PrintSides,
                        ReferencePrice = option.Price, CreatedAt = now
                    });
                }
            }
        }

        foreach (var (code, name, fee) in new[]
        {
            ("LOCAL_DEMO", "Khu vực nội thành mẫu", 20_000L),
            ("OTHER_DEMO", "Khu vực ngoài nội thành mẫu", 35_000L)
        })
        {
            if (!await db.ShippingFees.AnyAsync(region => region.RegionCode == code))
            {
                db.ShippingFees.Add(new ShippingFee { RegionCode = code, RegionName = name, FeeAmount = fee, CreatedAt = now });
            }
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedAccountsAsync(IServiceProvider services, string password)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { "Customer", "Staff", "Admin" })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                Verify(await roles.CreateAsync(new IdentityRole(role)));
            }

            var email = $"{role.ToLowerInvariant()}@demo.ichigo.test";
            var user = await users.FindByNameAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, FullName = $"Demo {role}" };
                Verify(await users.CreateAsync(user, password));
                Verify(await users.AddToRoleAsync(user, role));
            }
            else if (!await users.IsInRoleAsync(user, role))
            {
                throw new InvalidOperationException($"An account named {email} already exists with different permissions.");
            }
        }
    }

    private static void Verify(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }

    private sealed record ProductSeed(string Slug, string Name, string CategorySlug, string Description,
        int PrototypeId, OptionSeed[] Options);

    private sealed record OptionSeed(string Size, string Material, int PrintSides, long Price);
}

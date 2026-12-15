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
             new("30 × 70 cm", "Microfiber", 1, 150_000),
             new("30 × 70 cm", "Microfiber", 2, 180_000)]),
        new("custom-printed-slogan", "Custom Printed Slogan", "slogan", "Slogan in theo mẫu cá nhân hóa", 2,
            [new("20 × 100 cm", "Cotton", 1, 150_000), new("20 × 100 cm", "Cotton", 2, 190_000),
             new("20 × 60 cm", "Cotton", 1, 110_000)]),
        new("uchiwa-fan", "Uchiwa Fan", "quat", "Quạt cầm tay in hình thần tượng", 3,
            [new("30 cm", "PVC", 1, 85_000), new("30 cm", "PVC", 2, 110_000),
             new("25 cm", "PVC", 1, 70_000), new("25 cm", "PVC", 2, 95_000)]),
        new("custom-badge", "Custom Badge", "huy-hieu", "Huy hiệu in hình theo yêu cầu", 4,
            [new("32 mm", "Kim loại", 1, 35_000), new("44 mm", "Kim loại", 1, 45_000),
             new("58 mm", "Kim loại", 1, 55_000)]),
        new("photocard-set", "Photocard Set", "anh-in", "Bộ ảnh photocard cá nhân hóa", 5,
            [new("55 × 85 mm", "Giấy couche", 1, 45_000), new("55 × 85 mm", "Giấy couche", 2, 60_000),
             new("55 × 85 mm", "Giấy couche cán bóng", 2, 70_000)]),
        new("photo-print-postcard", "Photo Print / Postcard", "anh-in", "Ảnh in và postcard lưu niệm", 6,
            [new("A6", "Giấy couche", 1, 50_000), new("A6", "Giấy couche", 2, 65_000),
             new("A5", "Giấy couche", 1, 70_000)]),
        new("acrylic-standee", "Acrylic Standee", "phu-kien-mica", "Standee mica in hình cá nhân hóa", 7,
            [new("10 cm", "Mica", 1, 130_000), new("15 cm", "Mica", 1, 170_000),
             new("20 cm", "Mica", 1, 220_000)]),
        new("acrylic-keychain", "Acrylic Keychain", "phu-kien-mica", "Móc khóa mica theo thiết kế riêng", 8,
            [new("5 cm", "Mica", 1, 75_000), new("5 cm", "Mica", 2, 90_000),
             new("6 cm", "Mica", 1, 85_000)])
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
        await SeedRealMailboxCustomerAsync(scope.ServiceProvider, app.Configuration, password);
        await SeedVoucherDemoAsync(db, DateTime.UtcNow);
        await transaction.CommitAsync();
        app.Logger.LogInformation("Demo catalog, shipping fees and accounts are ready.");
    }

    public static async Task ResetDemoPasswordAsync(WebApplication app, string email)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException("Demo passwords can only be reset in Development.");

        var allowedEmails = new[] { "admin@demo.ichigo.test", "staff@demo.ichigo.test" };
        if (!allowedEmails.Contains(email, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Choose admin@demo.ichigo.test or staff@demo.ichigo.test.");

        var password = app.Configuration["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Set DemoData__Password before resetting a demo account.");

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync()).Any())
            throw new InvalidOperationException("Apply the database migrations before resetting a demo password.");

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
            throw new InvalidOperationException($"The demo account {email} does not exist or is inactive. Run --seed-demo first.");

        var requiredRole = email.StartsWith("admin@", StringComparison.OrdinalIgnoreCase) ? "Admin" : "Staff";
        if (!await users.IsInRoleAsync(user, requiredRole))
            throw new InvalidOperationException($"The account {email} does not have the {requiredRole} role.");

        var token = await users.GeneratePasswordResetTokenAsync(user);
        Verify(await users.ResetPasswordAsync(user, token, password));
        Verify(await users.ResetAccessFailedCountAsync(user));
        Verify(await users.SetLockoutEndDateAsync(user, null));
        Console.WriteLine($"Password reset successfully for {email}.");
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

        await db.SaveChangesAsync();
    }

    // GD7-04: an optional customer account on a real mailbox, so the end-to-end test receives every email.
    // The address comes from DemoData__CustomerEmail (environment variable or user secrets), never from the repository.
    private static async Task SeedRealMailboxCustomerAsync(IServiceProvider services, IConfiguration configuration, string password)
    {
        var email = configuration["DemoData:CustomerEmail"]?.Trim();
        if (string.IsNullOrEmpty(email)) return;
        if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            throw new InvalidOperationException("DemoData__CustomerEmail is not a valid email address.");

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var name = configuration["DemoData:CustomerName"]?.Trim();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, EmailConfirmed = true,
                FullName = string.IsNullOrEmpty(name) ? "Khách hàng thử nghiệm" : name
            };
            Verify(await users.CreateAsync(user, password));
            Verify(await users.AddToRoleAsync(user, "Customer"));
            return;
        }
        if (!await users.IsInRoleAsync(user, "Customer") || await users.IsInRoleAsync(user, "Staff") || await users.IsInRoleAsync(user, "Admin"))
            throw new InvalidOperationException($"The account {email} already exists with other permissions; it is left unchanged.");
        // The account is the tester's own: only unlock it, never reset a password they may have changed.
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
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
                user = new ApplicationUser { UserName = email, Email = email, FullName = role switch { "Customer" => "Nguyễn Minh Anh", "Staff" => "Lê Hoàng Nam", _ => "Phạm Thu Hà" } };
                Verify(await users.CreateAsync(user, password));
                Verify(await users.AddToRoleAsync(user, role));
            }
            else if (!await users.IsInRoleAsync(user, role))
            {
                throw new InvalidOperationException($"An account named {email} already exists with different permissions.");
            }
            else
            {
                // Demo addresses (@demo.ichigo.test) have no real mailbox, so "Quên mật khẩu" cannot help when someone
                // changed a demo password or locked the account with wrong attempts. Seeding again restores both.
                if (!await users.CheckPasswordAsync(user, password))
                {
                    var token = await users.GeneratePasswordResetTokenAsync(user);
                    Verify(await users.ResetPasswordAsync(user, token, password));
                }
                await users.SetLockoutEndDateAsync(user, null);
                await users.ResetAccessFailedCountAsync(user);
                if (!user.IsActive)
                {
                    user.IsActive = true;
                    Verify(await users.UpdateAsync(user));
                }
            }
        }
    }

    // GD5-17 demo data: vouchers for each validation case and two sent quotes for the demo customer.
    // These rows are clearly labelled as demo data; the staff quote screen (GD5-08) does not exist yet.
    private static async Task SeedVoucherDemoAsync(AppDbContext db, DateTime now)
    {
        var voucherSeeds = new[]
        {
            new Voucher { Code = "ICHIGO10", Name = "Giảm 10% tiền hàng", DiscountType = DiscountType.Percentage,
                DiscountValue = 10, MinimumOrderAmount = 100_000, MaximumDiscountAmount = 30_000, UsageLimit = 50,
                PerUserLimit = 1, StartAt = now.AddDays(-1), EndAt = now.AddDays(60), IsPublic = true, CreatedAt = now },
            new Voucher { Code = "GIAM50K", Name = "Giảm 50.000 ₫ cho đơn từ 300.000 ₫", DiscountType = DiscountType.FixedAmount,
                DiscountValue = 50_000, MinimumOrderAmount = 300_000, StartAt = now.AddDays(-1), EndAt = now.AddDays(60),
                IsPublic = true, CreatedAt = now },
            new Voucher { Code = "HETHAN10", Name = "Ưu đãi tháng trước", DiscountType = DiscountType.Percentage,
                DiscountValue = 10, StartAt = now.AddDays(-30), EndAt = now.AddDays(-1), CreatedAt = now },
            new Voucher { Code = "TAMNGUNG", Name = "Ưu đãi tạm ngừng", DiscountType = DiscountType.FixedAmount,
                DiscountValue = 20_000, StartAt = now.AddDays(-1), EndAt = now.AddDays(60), IsActive = false, CreatedAt = now }
        };
        foreach (var voucher in voucherSeeds)
        {
            if (!await db.Vouchers.AnyAsync(item => item.Code == voucher.Code))
            {
                db.Vouchers.Add(voucher);
            }
        }
        await db.SaveChangesAsync();

        // F32 demo: one free shipping program the admin can edit or turn off on Admin > Giao hàng.
        if (!await db.FreeShippingPrograms.AnyAsync())
        {
            db.FreeShippingPrograms.Add(new FreeShippingProgram
            {
                Name = "Hỗ trợ 30.000 ₫ phí giao nội thành cho đơn từ 300.000 ₫", MinimumGoodsAmount = 300_000,
                MaximumSupport = 30_000, InnerCityOnly = true, StartAt = now.AddDays(-1), EndAt = now.AddDays(60), CreatedAt = now
            });
            await db.SaveChangesAsync();
        }

        var customer = await db.Users.SingleAsync(user => user.NormalizedEmail == "CUSTOMER@DEMO.ICHIGO.TEST");
        var staff = await db.Users.SingleAsync(user => user.NormalizedEmail == "STAFF@DEMO.ICHIGO.TEST");
        await SeedSentQuoteAsync(db, now, "ICH-20261118-001", "fabric-slogan", 3, customer, staff);
        await SeedSentQuoteAsync(db, now, "ICH-20261118-002", "acrylic-keychain", 2, customer, staff);
        // GD5-12 demo batches and orders (paid, awaiting payment, sent quote) for the batch and Korea leg screens.
        await PreOrderBatchDemo.SeedAsync(db, now, customer.Id, staff.Id,
            (code, slug, quantity) => SeedSentQuoteAsync(db, now, code, slug, quantity, customer, staff));
    }

    private const string DemoShippingCode = "DEMO";
    private const long DemoShippingFee = 20_000;

    private static async Task SeedSentQuoteAsync(AppDbContext db, DateTime now, string orderCode, string productSlug,
        int quantity, ApplicationUser customer, ApplicationUser staff)
    {
        if (await db.Orders.AnyAsync(order => order.OrderCode == orderCode))
        {
            return;
        }

        var product = await db.Products.Include(item => item.Options).SingleAsync(item => item.Slug == productSlug);
        var option = product.Options.OrderBy(item => item.Id).First();
        var order = new Order
        {
            OrderCode = orderCode, UserId = customer.Id, CheckoutToken = Guid.NewGuid().ToString("N"),
            RecipientName = "Nguyễn Minh Anh", PhoneNumber = "0901234567", Email = customer.Email!,
            ProvinceOrCity = "Hồ Chí Minh", Ward = "Phường Xuân Hòa", AddressLine = "18 Võ Văn Tần",
            // Demo rows have no GHN ward; staff pick one on the order page before changing the delivery.
            ShippingRegionCodeSnapshot = DemoShippingCode, ShippingFeeAmountSnapshot = DemoShippingFee,
            ShippingFeeOriginalSnapshot = DemoShippingFee,
            Status = OrderStatus.AwaitingQuoteConfirmation, CreatedAt = now
        };
        var item = new OrderItem { Order = order, ProductId = product.Id, CreatedAt = now };
        db.Orders.Add(order);
        db.OrderItems.Add(item);
        await db.SaveChangesAsync();

        var revision = new OrderItemRevision
        {
            OrderItemId = item.Id, ProductId = product.Id, ProductOptionId = option.Id, RevisionNumber = 1,
            ProductNameSnapshot = product.Name, SizeSnapshot = option.Size, MaterialSnapshot = option.Material,
            PrintSidesSnapshot = option.PrintSides, ReferenceUnitPriceSnapshot = option.ReferencePrice, Quantity = quantity,
            ReviewStatus = DesignReviewStatus.Approved, ReviewedByUserId = staff.Id, ReviewedAt = now,
            CreatedByUserId = customer.Id, CreatedAt = now
        };
        db.OrderItemRevisions.Add(revision);
        await db.SaveChangesAsync();

        foreach (var side in option.PrintSides == 2 ? new[] { PrintSide.Front, PrintSide.Back } : new[] { PrintSide.Front })
        {
            db.DesignFiles.Add(new DesignFile
            {
                OrderItemRevisionId = revision.Id, Side = side, VersionNumber = 1,
                OriginalFileName = $"{productSlug}-{(side == PrintSide.Front ? "mat-truoc" : "mat-sau")}.png",
                StorageKey = $"demo/{orderCode}-{side}", ContentType = "image/png", FileSize = 1,
                ContentHash = "demo-placeholder", ReviewStatus = DesignReviewStatus.Approved,
                UploadedByUserId = customer.Id, ReviewedByUserId = staff.Id, UploadedAt = now, CreatedAt = now, ReviewedAt = now
            });
        }

        var subtotal = option.ReferencePrice * quantity;
        // Same rule as a quote made by staff: air freight by estimated weight, VKFTA duty (0%) with a C/O form VK.
        var importCosts = IchigoPrinting.Services.ImportCostPolicy.From(null);
        var freight = importCosts.Freight((long)importCosts.GramsPerUnit(productSlug) * quantity);
        var quote = new Quote
        {
            OrderId = order.Id, VersionNumber = 1, Status = QuoteStatus.Sent, Subtotal = subtotal, DiscountAmount = 0,
            ShippingRegionCodeSnapshot = DemoShippingCode,
            ImportFeeAmount = freight, InternationalShippingAmount = freight, ImportDutyAmount = 0,
            ImportDutyNote = IchigoPrinting.Services.ImportCostPolicy.DutyNote(true),
            ShippingFeeAmount = DemoShippingFee, TotalAmount = subtotal + freight + DemoShippingFee,
            VatRatePercent = IchigoPrinting.Services.TaxPolicy.VatRatePercent(now),
            CreatedByUserId = staff.Id, CreatedAt = now, SentAt = now, ExpiresAt = now.AddDays(14),
            Note = "Giá đã gồm in và gia công theo quy cách bạn chọn. Cước bay về Việt Nam tính theo cân nặng, thuế nhập khẩu 0% theo VKFTA."
        };
        db.Quotes.Add(quote);
        await db.SaveChangesAsync();

        db.QuoteItems.Add(new QuoteItem
        {
            QuoteId = quote.Id, OrderId = order.Id, OrderItemId = item.Id, OrderItemRevisionId = revision.Id,
            UnitPrice = option.ReferencePrice, LineTotal = subtotal
        });
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = null, NewStatus = OrderStatus.AwaitingQuoteConfirmation,
            ChangedByUserId = staff.Id, ChangedAt = now, Note = "Nhân viên đã gửi báo giá."
        });
        await db.SaveChangesAsync();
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

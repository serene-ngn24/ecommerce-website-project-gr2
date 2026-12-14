using System.Net;
using System.Diagnostics;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Controllers;
using IchigoPrinting.Data;
using IchigoPrinting.Infrastructure;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

var results = new List<(string Name, bool Passed)>();
var reuploadOrderId = 0;
var reuploadOldBackFileId = 0;
var reuploadNewBackFileId = 0;
void Check(string name, bool passed)
{
    results.Add((name, passed));
    Console.WriteLine($"{(passed ? "PASS" : "FAIL")} {name}");
}

var testDirectory = Path.Combine(Path.GetTempPath(), "ichigo-checkout-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testDirectory);
try
{
    var oldPath = Path.Combine(testDirectory, "old.sqlite");
    var freshPath = Path.Combine(testDirectory, "fresh.sqlite");
    var oldOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite($"Data Source={oldPath};Foreign Keys=True").Options;
    await using (var oldDb = new AppDbContext(oldOptions))
    {
        await oldDb.Database.MigrateAsync("20261207190355_AddProductOptionPromotions");
        oldDb.Users.Add(new ApplicationUser { Id = "history-user", UserName = "history-user" });
        await oldDb.SaveChangesAsync();
        await oldDb.Database.ExecuteSqlRawAsync("""
            INSERT INTO Orders (OrderCode, UserId, CheckoutToken, RecipientName, PhoneNumber, Email,
                ProvinceOrCity, Ward, AddressLine, Status, CreatedAt, ConcurrencyToken)
            VALUES ('ICH-20261207-001', 'history-user', 'history-token', 'History', '0900000000',
                'history@example.test', 'Old province', 'Old ward', 'Old address', 0,
                '2026-12-07 00:00:00', 'history-concurrency')
            """);
        Check("old migration and historical order created", await oldDb.Orders.CountAsync() == 1);
        await oldDb.Database.MigrateAsync();
        var oldOrder = await oldDb.Orders.AsNoTracking().SingleAsync();
        Check("historical order preserved without invented shipping fee",
            oldOrder.OrderCode == "ICH-20261207-001" && oldOrder.ShippingFeeAmountSnapshot is null &&
            oldOrder.ShippingRegionCodeSnapshot is null && oldOrder.RequestedVoucherCode is null);
        Check("upgraded model has no pending migration", !(await oldDb.Database.GetPendingMigrationsAsync()).Any());
        Check("EF model matches migration snapshot", !oldDb.Database.HasPendingModelChanges());
        Check("upgraded SQLite foreign keys valid", await ForeignKeysValidAsync(oldPath));
    }

    var freshOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlite($"Data Source={freshPath};Foreign Keys=True").Options;
    await using (var freshDb = new AppDbContext(freshOptions))
    {
        await freshDb.Database.MigrateAsync();
        Check("fresh database migrates to latest", !(await freshDb.Database.GetPendingMigrationsAsync()).Any());
        Check("fresh SQLite foreign keys valid", await ForeignKeysValidAsync(freshPath));

        var now = DateTime.UtcNow;
        freshDb.Users.AddRange(
            new ApplicationUser { Id = "customer-a", UserName = "customer-a", Email = "a@example.test" },
            new ApplicationUser { Id = "customer-b", UserName = "customer-b", Email = "b@example.test" },
            new ApplicationUser { Id = "staff-test", UserName = "staff-test", Email = "staff@example.test" },
            new ApplicationUser { Id = "admin-test", UserName = "admin-test", Email = "admin@example.test" });
        var category = new Category { Name = "Slogan", Slug = "slogan", CreatedAt = now };
        var product = new Product
        {
            Category = category, Name = "Test Slogan", Slug = "test-slogan", Description = "Test",
            ImagePath = "images/product-1.jpg", CreatedAt = now
        };
        var option = new ProductOption
        {
            Product = product, Size = "20 cm", Material = "Cotton", PrintSides = 1,
            ReferencePrice = 120_000, CreatedAt = now
        };
        freshDb.ProductOptions.Add(option);
        freshDb.ShippingFees.Add(new ShippingFee
        {
            RegionCode = "LOCAL_TEST", RegionName = "Local test", FeeAmount = 20_000, CreatedAt = now
        });
        freshDb.Vouchers.Add(new Voucher
        {
            Code = "DEMO10", Name = "Demo voucher", DiscountType = DiscountType.FixedAmount,
            DiscountValue = 10_000, MinimumOrderAmount = 0, UsageLimit = 5,
            StartAt = now.AddDays(-1), EndAt = now.AddDays(1), IsPublic = true,
            CreatedAt = now
        });
        await freshDb.SaveChangesAsync();
        var staffRole = new IdentityRole("Staff") { NormalizedName = "STAFF" };
        var adminRole = new IdentityRole("Admin") { NormalizedName = "ADMIN" };
        freshDb.Roles.AddRange(staffRole, adminRole);
        await freshDb.SaveChangesAsync();
        freshDb.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "staff-test", RoleId = staffRole.Id },
            new IdentityUserRole<string> { UserId = "admin-test", RoleId = adminRole.Id });
        await freshDb.SaveChangesAsync();

        var protection = new EphemeralDataProtectionProvider();
        var baseResolver = new ShippingRegionResolver(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Shipping:AddressRules:0:Code"] = "LOCAL_TEST",
                ["Shipping:AddressRules:0:Locality"] = "Quận 1",
                ["Shipping:AddressRules:0:Clues:0"] = "Quận 1"
            }).Build());
        OrderService Orders(AppDbContext context) => new(context,
            new CartService(context, new ProductCatalog(context)), protection, TimeProvider.System,
            NullLogger<OrderService>.Instance, baseResolver);
        var cart = new CartService(freshDb, new ProductCatalog(freshDb));
        var added = await cart.AddAsync("customer-a", new AddCartItemInput
            { ProductOptionId = option.Id, Quantity = 2, CustomerNote = "Print red" }, default);
        Check("cart fixture created", added.Status == CartChangeStatus.Success);
        freshDb.DesignFiles.Add(new DesignFile
        {
            CartItemId = added.CartItemId, Side = PrintSide.Front, VersionNumber = 1,
            OriginalFileName = "slogan.png", StorageKey = "private/test-slogan",
            ContentType = "image/png", FileSize = 128, ContentHash = "test-hash",
            UploadedByUserId = "customer-a", UploadedAt = now, CreatedAt = now,
            ReviewStatus = DesignReviewStatus.Pending
        });
        await freshDb.SaveChangesAsync();

        var orders = Orders(freshDb);
        var preview = await orders.GetPreviewAsync("customer-a", default);
        Check("checkout preview has live price and shipping", preview.Blockers.Count == 0 &&
            preview.Cart.Subtotal == 240_000 && preview.Regions.Single().FeeAmount == 20_000);
        CheckoutInput Input(string token) => new()
        {
            RecipientName = "Test Customer", PhoneNumber = "0900000000", Email = "a@example.test",
            ProvinceOrCity = "TP. Hồ Chí Minh", Ward = "Ward 1", AddressLine = "123 Test Road, Quận 1",
            ShippingRegionCode = "LOCAL_TEST", RequestedVoucherCode = " demo10 ",
            CustomerNote = "Deliver carefully", CheckoutToken = token
        };
        var input = Input(preview.CheckoutToken);
        var created = await orders.CreateAsync("customer-a", input, default);
        Check("valid checkout creates order", created.Status == CheckoutStatus.Created && created.OrderId > 0);
        var order = await freshDb.Orders.AsNoTracking().SingleAsync(item => item.Id == created.OrderId);
        Check("order code, status, shipping and voucher snapshots", order.OrderCode.StartsWith("ICH-") &&
            order.Status == OrderStatus.PendingReview && order.ShippingRegionCodeSnapshot == "LOCAL_TEST" &&
            order.ShippingFeeAmountSnapshot == 20_000 && order.RequestedVoucherCode == "DEMO10");
        Check("delivery fields stored", order.RecipientName == "Test Customer" &&
            order.PhoneNumber == "0900000000" && order.AddressLine == "123 Test Road, Quận 1");
        var item = await freshDb.OrderItems.AsNoTracking().SingleAsync(row => row.OrderId == order.Id);
        var revision = await freshDb.OrderItemRevisions.AsNoTracking().SingleAsync(row => row.OrderItemId == item.Id);
        Check("order item and V01 revision", item.ProductId == product.Id &&
            revision.RevisionNumber == 1 && revision.Quantity == 2 &&
            revision.ProductOptionId == option.Id && revision.ReferenceUnitPriceSnapshot == 120_000);
        var officialFile = await freshDb.DesignFiles.AsNoTracking()
            .SingleAsync(file => file.OrderItemRevisionId == revision.Id);
        Check("design file and StorageKey preserved", officialFile.StorageKey == "private/test-slogan" &&
            officialFile.OriginalFileName == "slogan.png" && officialFile.CartItemId is null &&
            officialFile.VersionNumber == 1);
        Check("initial status history written", await freshDb.OrderStatusHistory.AnyAsync(history =>
            history.OrderId == order.Id && history.PreviousStatus == null &&
            history.NewStatus == OrderStatus.PendingReview));
        Check("cart cleared and badge zero", !await freshDb.CartItems.AnyAsync(row => row.UserId == "customer-a") &&
            await cart.GetBadgeQuantityAsync("customer-a", default) == 0);
        Check("checkout does not create quote or payment", !await freshDb.Quotes.AnyAsync() &&
            !await freshDb.Payments.AnyAsync());
        Check("voucher is only requested, no use recorded", (await freshDb.Vouchers.AsNoTracking()
            .SingleAsync()).UsageLimit == 5 && !await freshDb.Quotes.AnyAsync(row => row.VoucherId != null));
        var fee = await freshDb.ShippingFees.SingleAsync();
        fee.FeeAmount = 99_000;
        await freshDb.SaveChangesAsync();
        Check("shipping snapshot stable after tariff update", (await freshDb.Orders.AsNoTracking()
            .SingleAsync(row => row.Id == order.Id)).ShippingFeeAmountSnapshot == 20_000);

        var quoteVoucherService = new QuoteVouchers(freshDb, TimeProvider.System);
        var quotationService = new QuotationService(freshDb, baseResolver, quoteVoucherService, TimeProvider.System);
        async Task<(Order Order, OrderItem Item, OrderItemRevision Revision)> AddApprovedOrderAsync(
            string orderCode, string? regionCode, long? shippingAmount, string? requestedVoucherCode = null)
        {
            var readyOrder = new Order
            {
                OrderCode = orderCode, UserId = "customer-a", CheckoutToken = Guid.NewGuid().ToString("N"),
                RecipientName = "Quote Customer", PhoneNumber = "0900000000", Email = "a@example.test",
                ProvinceOrCity = "TP. Hồ Chí Minh", Ward = "Phường 1",
                AddressLine = "123 Main Road, Quận 1",
                ShippingRegionCodeSnapshot = regionCode, ShippingFeeAmountSnapshot = shippingAmount,
                RequestedVoucherCode = requestedVoucherCode,
                Status = OrderStatus.PendingReview, CreatedAt = now
            };
            freshDb.Orders.Add(readyOrder);
            await freshDb.SaveChangesAsync();
            var readyItem = new OrderItem { OrderId = readyOrder.Id, ProductId = product.Id, CreatedAt = now };
            freshDb.OrderItems.Add(readyItem);
            await freshDb.SaveChangesAsync();
            var readyRevision = new OrderItemRevision
            {
                OrderItemId = readyItem.Id, ProductId = product.Id, ProductOptionId = option.Id,
                RevisionNumber = 1, ProductNameSnapshot = product.Name, SizeSnapshot = option.Size,
                MaterialSnapshot = option.Material, PrintSidesSnapshot = 1,
                ReferenceUnitPriceSnapshot = 120_000, Quantity = 1,
                ReviewStatus = DesignReviewStatus.Approved, ReviewedByUserId = "customer-a", ReviewedAt = now,
                CreatedByUserId = "customer-a", CreatedAt = now
            };
            freshDb.OrderItemRevisions.Add(readyRevision);
            await freshDb.SaveChangesAsync();
            freshDb.DesignFiles.Add(new DesignFile
            {
                OrderItemRevisionId = readyRevision.Id, Side = PrintSide.Front, VersionNumber = 1,
                OriginalFileName = "approved.png", StorageKey = "private/approved-" + readyRevision.Id,
                ContentType = "image/png", FileSize = 64, ContentHash = "approved-" + readyRevision.Id,
                ReviewStatus = DesignReviewStatus.Approved, UploadedByUserId = "customer-a",
                ReviewedByUserId = "customer-a", UploadedAt = now, ReviewedAt = now, CreatedAt = now
            });
            await freshDb.SaveChangesAsync();
            return (readyOrder, readyItem, readyRevision);
        }

        QuoteSaveForm QuoteForm(OrderItem readyItem, string? addressLine = null,
            string recipientName = "Quote Customer", string phoneNumber = "0900000000",
            int? expectedQuoteId = null) => new()
        {
            ExpectedQuoteId = expectedQuoteId,
            RecipientName = recipientName, PhoneNumber = phoneNumber,
            ProvinceOrCity = "TP. Hồ Chí Minh", Ward = "Phường 1",
            AddressLine = addressLine ?? "123 Main Road, Quận 1",
            Lines = [new QuoteSaveLine { OrderItemId = readyItem.Id, UnitPrice = 120_000 }]
        };
        var ghnFixture = await AddApprovedOrderAsync("ICH-20261208-901", "GHN-TEST", 0);
        var invalidGhnSnapshotRejected = false;
        await using (var constraintDb = new AppDbContext(freshOptions))
        {
            var invalidGhnOrder = await constraintDb.Orders.SingleAsync(order => order.Id == ghnFixture.Order.Id);
            invalidGhnOrder.ShippingFeeAmountSnapshot = null;
            try { await constraintDb.SaveChangesAsync(); }
            catch (DbUpdateException) { invalidGhnSnapshotRejected = true; }
        }
        Check("schema rejects GHN region without paired shipping fee", invalidGhnSnapshotRejected);
        Check("GHN first quote uses zero order shipping snapshot", await quotationService.SaveAndSendAsync(
            ghnFixture.Order.Id, "customer-a", QuoteForm(ghnFixture.Item), default) == QuoteSaveStatus.Success);
        var ghnQuoteOne = await freshDb.Quotes.AsNoTracking().SingleAsync(quote => quote.OrderId == ghnFixture.Order.Id);
        Check("GHN quote stores delivery address and snapshot total", ghnQuoteOne.ShippingRegionCodeSnapshot == "GHN-TEST" &&
            ghnQuoteOne.ShippingFeeAmount == 0 && ghnQuoteOne.TotalAmount == 120_000 &&
            ghnQuoteOne.AddressLineSnapshot == ghnFixture.Order.AddressLine);
        Check("stale first-quote form cannot create another revision", await quotationService.SaveAndSendAsync(
            ghnFixture.Order.Id, "customer-a", QuoteForm(ghnFixture.Item), default) == QuoteSaveStatus.Conflict &&
            await freshDb.Quotes.CountAsync(quote => quote.OrderId == ghnFixture.Order.Id) == 1);
        fee.FeeAmount = 99_000;
        await freshDb.SaveChangesAsync();
        var contactOnlyFixture = await AddApprovedOrderAsync("ICH-20261208-905", "GHN-TEST", 0);
        await quotationService.SaveAndSendAsync(contactOnlyFixture.Order.Id, "customer-a",
            QuoteForm(contactOnlyFixture.Item), default);
        var contactQuoteOne = await freshDb.Quotes.AsNoTracking()
            .SingleAsync(quote => quote.OrderId == contactOnlyFixture.Order.Id);
        Check("recipient name and phone change preserves shipping fee", await quotationService.SaveAndSendAsync(
            contactOnlyFixture.Order.Id, "customer-a",
            QuoteForm(contactOnlyFixture.Item, recipientName: "Updated Recipient", phoneNumber: "0911111111",
                expectedQuoteId: contactQuoteOne.Id),
            default) == QuoteSaveStatus.Success &&
            await freshDb.Quotes.AsNoTracking().AnyAsync(quote => quote.OrderId == contactOnlyFixture.Order.Id &&
                quote.VersionNumber == 2 && quote.RecipientNameSnapshot == "Updated Recipient" &&
                quote.PhoneNumberSnapshot == "0911111111" && quote.ShippingRegionCodeSnapshot == "GHN-TEST" &&
                quote.ShippingFeeAmount == 0));
        Check("same-address revision retains old shipping snapshot", await quotationService.SaveAndSendAsync(
            ghnFixture.Order.Id, "customer-a", QuoteForm(ghnFixture.Item, expectedQuoteId: ghnQuoteOne.Id), default) == QuoteSaveStatus.Success);
        var ghnQuoteTwo = await freshDb.Quotes.AsNoTracking()
            .SingleAsync(quote => quote.OrderId == ghnFixture.Order.Id && quote.VersionNumber == 2);
        Check("same-address revision keeps zero fee despite tariff change", ghnQuoteTwo.ShippingFeeAmount == 0 &&
            ghnQuoteTwo.ShippingRegionCodeSnapshot == "GHN-TEST");
        Check("changed-address revision prices from active region fee", await quotationService.SaveAndSendAsync(
            ghnFixture.Order.Id, "customer-a", QuoteForm(ghnFixture.Item, "456 New Road, Quận 1",
                expectedQuoteId: ghnQuoteTwo.Id), default) ==
            QuoteSaveStatus.Success);
        var ghnQuoteThree = await freshDb.Quotes.AsNoTracking()
            .SingleAsync(quote => quote.OrderId == ghnFixture.Order.Id && quote.VersionNumber == 3);
        Check("changed-address revision snapshots new fee and total", ghnQuoteThree.AddressLineSnapshot ==
            "456 New Road, Quận 1" && ghnQuoteThree.ShippingRegionCodeSnapshot == "LOCAL_TEST" &&
            ghnQuoteThree.ShippingFeeAmount == 99_000 && ghnQuoteThree.TotalAmount == 219_000);
        Check("order shipping snapshot is never overwritten", (await freshDb.Orders.AsNoTracking()
            .SingleAsync(item => item.Id == ghnFixture.Order.Id)).ShippingRegionCodeSnapshot == "GHN-TEST" &&
            (await freshDb.Orders.AsNoTracking().SingleAsync(item => item.Id == ghnFixture.Order.Id))
            .ShippingFeeAmountSnapshot == 0);
        Check("old quote revisions superseded", await freshDb.Quotes.AsNoTracking().CountAsync(quote =>
            quote.OrderId == ghnFixture.Order.Id && quote.Status == QuoteStatus.Superseded) == 2);
        var customerQuotes = new CustomerOrders(freshDb, TimeProvider.System, quoteVoucherService);
        Check("superseded quote cannot be accepted", await customerQuotes.AcceptQuoteAsync(
            "customer-a", ghnQuoteOne.Id, default) == QuoteActionResult.NotEligible);
        Check("superseded quote cannot be paid", await customerQuotes.SimulatePaymentAsync("customer-a",
            new SimulatedPaymentForm
            {
                QuoteId = ghnQuoteOne.Id, IdempotencyKey = "superseded-quote-payment",
                Outcome = SimulatedPaymentOutcome.Succeeded
            }, default) == PaymentActionResult.NotEligible);
        Check("acceptance uses latest quote revision", await customerQuotes.AcceptQuoteAsync(
            "customer-a", ghnQuoteThree.Id, default) == QuoteActionResult.Success);
        Check("payment uses accepted quote revision amount", await customerQuotes.SimulatePaymentAsync("customer-a",
            new SimulatedPaymentForm
            {
                QuoteId = ghnQuoteThree.Id, IdempotencyKey = "quote-revision-payment",
                Outcome = SimulatedPaymentOutcome.Succeeded
            }, default) == PaymentActionResult.SimulatedSuccess &&
            await freshDb.Payments.AsNoTracking().AnyAsync(payment => payment.QuoteId == ghnQuoteThree.Id &&
                payment.Amount == ghnQuoteThree.TotalAmount));
        var missingSnapshotFixture = await AddApprovedOrderAsync("ICH-20261208-902", null!, null);
        Check("GHN-like legacy order without snapshot blocks quote", await quotationService.SaveAndSendAsync(
            missingSnapshotFixture.Order.Id, "customer-a", QuoteForm(missingSnapshotFixture.Item), default) ==
            QuoteSaveStatus.MissingShippingSnapshot &&
            !await freshDb.Quotes.AnyAsync(quote => quote.OrderId == missingSnapshotFixture.Order.Id));
        var nonGhnFixture = await AddApprovedOrderAsync("ICH-20261208-903", "LOCAL_TEST", 31_000, "DEMO10");
        var nonGhnCreated = await quotationService.SaveAndSendAsync(
            nonGhnFixture.Order.Id, "customer-a", QuoteForm(nonGhnFixture.Item), default);
        var nonGhnQuote = await freshDb.Quotes.AsNoTracking()
            .SingleAsync(quote => quote.OrderId == nonGhnFixture.Order.Id);
        Check("non-GHN first quote also uses order snapshot", nonGhnCreated == QuoteSaveStatus.Success &&
            nonGhnQuote.ShippingFeeAmount == 31_000 && nonGhnQuote.ShippingRegionCodeSnapshot == "LOCAL_TEST");
        Check("requested voucher is stored and calculated on quote revision", nonGhnQuote.VoucherCodeSnapshot ==
            "DEMO10" && nonGhnQuote.DiscountAmount == 10_000 && nonGhnQuote.TotalAmount == 141_000);
        var voucherPreview = await quoteVoucherService.PreviewForCustomerAsync(
            "customer-a", nonGhnQuote.Id, "DEMO10", default);
        Check("voucher preview and accept recheck retain quote shipping", voucherPreview.Pricing is
            { ShippingFeeAmount: 31_000, DiscountAmount: 10_000, TotalAmount: 141_000 } &&
            await quoteVoucherService.RecheckForAcceptAsync(nonGhnQuote, "customer-a", default) ==
            QuoteVoucherStatus.Ready);
        var supersededFixture = await AddApprovedOrderAsync("ICH-20261208-904", "GHN-TEST", 0);
        await quotationService.SaveAndSendAsync(supersededFixture.Order.Id, "customer-a",
            QuoteForm(supersededFixture.Item), default);
        var supersededQuoteOne = await freshDb.Quotes.AsNoTracking()
            .SingleAsync(quote => quote.OrderId == supersededFixture.Order.Id);
        await quotationService.SaveAndSendAsync(supersededFixture.Order.Id, "customer-a",
            QuoteForm(supersededFixture.Item, "456 New Road, Quận 1",
                expectedQuoteId: supersededQuoteOne.Id), default);
        var supersededQuote = await freshDb.Quotes.SingleAsync(quote =>
            quote.OrderId == supersededFixture.Order.Id && quote.VersionNumber == 2);
        supersededQuote.Status = QuoteStatus.Superseded;
        supersededQuote.SupersededAt = now;
        supersededFixture.Order.Status = OrderStatus.PendingReview;
        await freshDb.SaveChangesAsync();
        Check("revision after superseded quote retains latest address and fee", await quotationService.SaveAndSendAsync(
            supersededFixture.Order.Id, "customer-a",
            QuoteForm(supersededFixture.Item, "456 New Road, Quận 1", expectedQuoteId: supersededQuote.Id), default) == QuoteSaveStatus.Success &&
            await freshDb.Quotes.AsNoTracking().AnyAsync(quote => quote.OrderId == supersededFixture.Order.Id &&
                quote.VersionNumber == 3 && quote.AddressLineSnapshot == "456 New Road, Quận 1" &&
                quote.ShippingRegionCodeSnapshot == "LOCAL_TEST" && quote.ShippingFeeAmount == 99_000));

        Check("same token returns original order", (await orders.CreateAsync("customer-a", input, default))
            is { Status: CheckoutStatus.Existing, OrderId: var sameId } && sameId == order.Id);
        var newCart = await cart.AddAsync("customer-a", new AddCartItemInput
            { ProductOptionId = option.Id, Quantity = 1 }, default);
        Check("old token leaves new cart intact", (await orders.CreateAsync("customer-a", input, default))
            .Status == CheckoutStatus.Existing && await freshDb.CartItems.AnyAsync(row => row.Id == newCart.CartItemId));
        Check("receipt ownership enforced", await orders.GetReceiptAsync("customer-b", order.Id, default) is null &&
            await orders.GetReceiptAsync("customer-a", order.Id, default) is not null);
        Check("empty cart blocked", (await orders.CreateAsync("customer-b",
            Input((await orders.GetPreviewAsync("customer-b", default)).CheckoutToken), default))
            .Status == CheckoutStatus.EmptyCart);
        var invalidPhone = Input(preview.CheckoutToken);
        invalidPhone.PhoneNumber = "abc";
        Check("invalid phone blocked", (await orders.CreateAsync("customer-a", invalidPhone, default))
            .Status == CheckoutStatus.Invalid);
        var internationalPhone = Input(preview.CheckoutToken);
        internationalPhone.PhoneNumber = "+84900000000";
        Check("Vietnamese +84 phone format passes input validation",
            System.ComponentModel.DataAnnotations.Validator.TryValidateObject(internationalPhone,
                new System.ComponentModel.DataAnnotations.ValidationContext(internationalPhone), [], true));
        var oversizedCheckout = Input(preview.CheckoutToken);
        oversizedCheckout.CustomerNote = new string('x', 2001);
        Check("oversized checkout note rejected before persistence",
            (await orders.CreateAsync("customer-a", oversizedCheckout, default)).Status == CheckoutStatus.Invalid);
        var invalidContact = Input(preview.CheckoutToken);
        invalidContact.Email = "not-an-email";
        Check("invalid contact email rejected", (await orders.CreateAsync("customer-a", invalidContact, default))
            .Status == CheckoutStatus.Invalid);
        var missingFilePreview = await orders.GetPreviewAsync("customer-a", default);
        Check("required design file missing blocks checkout", missingFilePreview.Blockers.Count > 0 &&
            (await orders.CreateAsync("customer-a", Input(missingFilePreview.CheckoutToken), default))
                .Status == CheckoutStatus.MissingDesign);
        var wrongOwnerFile = new DesignFile
        {
            CartItemId = newCart.CartItemId, Side = PrintSide.Front, VersionNumber = 1,
            OriginalFileName = "wrong-owner.png", StorageKey = "private/wrong-owner",
            ContentType = "image/png", FileSize = 128, ContentHash = "wrong-owner-hash",
            UploadedByUserId = "customer-b", UploadedAt = now, CreatedAt = now,
            ReviewStatus = DesignReviewStatus.Pending
        };
        freshDb.DesignFiles.Add(wrongOwnerFile);
        await freshDb.SaveChangesAsync();
        var wrongOwnerPreview = await orders.GetPreviewAsync("customer-a", default);
        Check("foreign design file blocks checkout", wrongOwnerPreview.Blockers.Any(reason =>
            reason.Contains("không thuộc")) &&
            (await orders.CreateAsync("customer-a", Input(wrongOwnerPreview.CheckoutToken), default))
                .Status == CheckoutStatus.MissingDesign);
        wrongOwnerFile.UploadedByUserId = "customer-a";
        await freshDb.SaveChangesAsync();
        var ready = await orders.GetPreviewAsync("customer-a", default);
        var wrongRegion = Input(ready.CheckoutToken);
        wrongRegion.ShippingRegionCode = "UNKNOWN";
        wrongRegion.AddressLine = "123 Test Road, Quận 99";
        Check("invalid shipping region rejected", (await orders.CreateAsync("customer-a", wrongRegion, default))
            .Status == CheckoutStatus.InvalidRegion);
        var changedForm = Input(preview.CheckoutToken);
        changedForm.AddressLine = "456 Changed address";
        Check("reused token with changed delivery is conflict", (await orders.CreateAsync("customer-a", changedForm, default))
            .Status == CheckoutStatus.Conflict);
        fee.FeeAmount = 88_000;
        await freshDb.SaveChangesAsync();
        Check("shipping fee change requires review", (await orders.CreateAsync("customer-a", Input(ready.CheckoutToken), default))
            .Status == CheckoutStatus.CartChanged);
        ready = await orders.GetPreviewAsync("customer-a", default);
        var currentLine = ready.Cart.Items.Single();
        await cart.UpdateQuantityAsync("customer-a", currentLine.Id, 3, currentLine.ConcurrencyToken, default);
        Check("cart change requires review", (await orders.CreateAsync("customer-a", Input(ready.CheckoutToken), default))
            .Status == CheckoutStatus.CartChanged);

        ready = await orders.GetPreviewAsync("customer-a", default);
        await freshDb.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER checkout_test_abort BEFORE INSERT ON OrderStatusHistory
            BEGIN SELECT RAISE(ABORT, 'fixture rollback'); END;
            """);
        var countBeforeFault = await freshDb.Orders.CountAsync();
        var failed = await orders.CreateAsync("customer-a", Input(ready.CheckoutToken), default);
        await freshDb.Database.ExecuteSqlRawAsync("DROP TRIGGER checkout_test_abort");
        Check("failure midway rolls back order", failed.Status == CheckoutStatus.Conflict &&
            await freshDb.Orders.CountAsync() == countBeforeFault);
        Check("rollback preserves cart and design", await freshDb.CartItems.AnyAsync(row => row.Id == newCart.CartItemId) &&
            await freshDb.DesignFiles.AnyAsync(file => file.CartItemId == newCart.CartItemId &&
                file.StorageKey == "private/wrong-owner"));
        Check("retry after rollback creates order", (await orders.CreateAsync("customer-a",
            Input(ready.CheckoutToken), default)).Status == CheckoutStatus.Created);
        var missingName = Input(ready.CheckoutToken);
        missingName.RecipientName = "";
        Check("missing delivery name rejected", (await orders.CreateAsync("customer-a", missingName, default))
            .Status == CheckoutStatus.Invalid);

        async Task<int> AddReadyCartAsync(string userId)
        {
            var addedItem = await cart.AddAsync(userId, new AddCartItemInput
                { ProductOptionId = option.Id, Quantity = 1 }, default);
            freshDb.DesignFiles.Add(new DesignFile
            {
                CartItemId = addedItem.CartItemId, Side = PrintSide.Front, VersionNumber = 1,
                OriginalFileName = "ready.png", StorageKey = "private/ready-" + Guid.NewGuid().ToString("N"),
                ContentType = "image/png", FileSize = 64, ContentHash = "ready-hash",
                UploadedByUserId = userId, UploadedAt = now, CreatedAt = now,
                ReviewStatus = DesignReviewStatus.Pending
            });
            await freshDb.SaveChangesAsync();
            return addedItem.CartItemId!.Value;
        }

        var inactiveCartId = await AddReadyCartAsync("customer-a");
        var activePreview = await orders.GetPreviewAsync("customer-a", default);
        var mutableOption = await freshDb.ProductOptions.SingleAsync(row => row.Id == option.Id);
        mutableOption.IsActive = false;
        await freshDb.SaveChangesAsync();
        Check("option deactivation requires review", (await orders.CreateAsync("customer-a",
            Input(activePreview.CheckoutToken), default)).Status == CheckoutStatus.CartChanged &&
            (await orders.GetPreviewAsync("customer-a", default)).Blockers.Count > 0);
        mutableOption.IsActive = true;
        await freshDb.SaveChangesAsync();
        var inactiveLine = (await cart.GetPageAsync("customer-a", false, default)).Items
            .Single(row => row.Id == inactiveCartId);
        await cart.RemoveAsync("customer-a", inactiveCartId, inactiveLine.ConcurrencyToken, default);

        await AddReadyCartAsync("customer-b");
        var bPreview = await orders.GetPreviewAsync("customer-b", default);
        var bInput = Input(bPreview.CheckoutToken);
        bInput.Email = "b@example.test";
        await using (var firstDb = new AppDbContext(freshOptions))
        await using (var secondDb = new AppDbContext(freshOptions))
        {
            var pair = await Task.WhenAll(Orders(firstDb).CreateAsync("customer-b", bInput, default),
                Orders(secondDb).CreateAsync("customer-b", bInput, default));
            Check("concurrent same token creates one order", pair.Count(result => result.Status == CheckoutStatus.Created) == 1 &&
                pair.Count(result => result.Status == CheckoutStatus.Existing) == 1 &&
                await freshDb.Orders.CountAsync(row => row.UserId == "customer-b") == 1);
        }

        await AddReadyCartAsync("customer-b");
        var bToken1 = (await orders.GetPreviewAsync("customer-b", default)).CheckoutToken;
        var bToken2 = (await orders.GetPreviewAsync("customer-b", default)).CheckoutToken;
        var bInput1 = Input(bToken1); bInput1.Email = "b@example.test";
        var bInput2 = Input(bToken2); bInput2.Email = "b@example.test";
        await using (var firstDb = new AppDbContext(freshOptions))
        await using (var secondDb = new AppDbContext(freshOptions))
        {
            var pair = await Task.WhenAll(Orders(firstDb).CreateAsync("customer-b", bInput1, default),
                Orders(secondDb).CreateAsync("customer-b", bInput2, default));
            Check("concurrent different tokens cannot duplicate one cart", pair.Count(result =>
                result.Status == CheckoutStatus.Created) == 1 &&
                pair.Count(result => result.Status is CheckoutStatus.EmptyCart or CheckoutStatus.CartChanged) == 1 &&
                await freshDb.Orders.CountAsync(row => row.UserId == "customer-b") == 2);
        }
        var allCodes = await freshDb.Orders.Select(row => row.OrderCode).ToListAsync();
        Check("daily order codes are unique", allCodes.Count == allCodes.Distinct().Count() &&
            allCodes.All(code => System.Text.RegularExpressions.Regex.IsMatch(code, @"^ICH-\d{8}-\d{3}$")));

        var collisionCartId = await AddReadyCartAsync("customer-a");
        var collisionToken = (await orders.GetPreviewAsync("customer-a", default)).CheckoutToken;
        var orderCountBeforeCollision = await freshDb.Orders.CountAsync();
        await freshDb.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER checkout_test_code_collision BEFORE INSERT ON Orders
            WHEN NEW.UserId = 'customer-a'
            BEGIN
                INSERT INTO Orders (OrderCode, UserId, CheckoutToken, RecipientName, PhoneNumber, Email,
                    ProvinceOrCity, Ward, AddressLine, Status, CreatedAt, ConcurrencyToken,
                    ShippingRegionCodeSnapshot, ShippingFeeAmountSnapshot)
                VALUES (NEW.OrderCode, NEW.UserId, NEW.CheckoutToken || '-collision', NEW.RecipientName,
                    NEW.PhoneNumber, NEW.Email, NEW.ProvinceOrCity, NEW.Ward, NEW.AddressLine,
                    NEW.Status, NEW.CreatedAt, NEW.ConcurrencyToken || '-collision',
                    NEW.ShippingRegionCodeSnapshot, NEW.ShippingFeeAmountSnapshot);
            END;
            """);
        var collisionResult = await orders.CreateAsync("customer-a", Input(collisionToken), default);
        await freshDb.Database.ExecuteSqlRawAsync("DROP TRIGGER checkout_test_code_collision");
        Check("forced order code collision is bounded and preserves cart", collisionResult.Status ==
            CheckoutStatus.Conflict && await freshDb.Orders.CountAsync() == orderCountBeforeCollision &&
            await freshDb.CartItems.AnyAsync(row => row.Id == collisionCartId) &&
            await freshDb.DesignFiles.AnyAsync(file => file.CartItemId == collisionCartId));
        var collisionLine = (await cart.GetPageAsync("customer-a", false, default)).Items
            .Single(row => row.Id == collisionCartId);
        await cart.RemoveAsync("customer-a", collisionCartId, collisionLine.ConcurrencyToken, default);

        var fanCategory = new Category { Name = "Quạt", Slug = "quat", CreatedAt = now };
        var fan = new Product { Category = fanCategory, Name = "Test Uchiwa", Slug = "test-uchiwa",
            Description = "Test", ImagePath = "images/product-3.jpg", CreatedAt = now };
        var fanOneSide = new ProductOption { Product = fan, Size = "30 cm", Material = "PVC",
            PrintSides = 1, ReferencePrice = 90_000, CreatedAt = now };
        var fanTwoSides = new ProductOption { Product = fan, Size = "35 cm", Material = "Acrylic",
            PrintSides = 2, ReferencePrice = 150_000, CreatedAt = now };
        freshDb.ProductOptions.AddRange(fanOneSide, fanTwoSides);
        await freshDb.SaveChangesAsync();
        await AddReadyCartAsync("customer-a");
        // HTTP checkout uses the real physical storage validation, so materialize a synthetic PNG fixture.
        var storageRoot = Path.Combine(testDirectory, "uploads");
        Directory.CreateDirectory(storageRoot);
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/l6cAAAAASUVORK5CYII=");
        var pendingFiles = await freshDb.DesignFiles.Where(file => file.CartItemId != null).ToListAsync();
        foreach (var file in pendingFiles)
        {
            file.StorageKey = Guid.NewGuid().ToString("N") + ".png";
            file.FileSize = png.Length;
            file.ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png));
            await File.WriteAllBytesAsync(Path.Combine(storageRoot, file.StorageKey), png);
        }
        await freshDb.SaveChangesAsync();
        Check("physical checkout fixture matches metadata", pendingFiles.Count > 0 &&
            pendingFiles.All(file => File.Exists(Path.Combine(storageRoot, file.StorageKey))));

        var repository = new DirectoryInfo(AppContext.BaseDirectory);
        while (repository is not null && !Directory.Exists(Path.Combine(repository.FullName,
                   "src", "IchigoPrinting", "wwwroot"))) repository = repository.Parent;
        if (repository is null) throw new InvalidOperationException("Cannot find checkout test web root.");
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            WebRootPath = Path.Combine(repository.FullName, "src", "IchigoPrinting", "wwwroot")
        });
        builder.Configuration["DesignStorage:Root"] = storageRoot;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Shipping:AddressRules:0:Code"] = "LOCAL_TEST",
            ["Shipping:AddressRules:0:Locality"] = "Quận 1",
            ["Shipping:AddressRules:0:Clues:0"] = "Quận 1"
        });
        if (args.Contains("--preview", StringComparer.Ordinal))
        {
            freshDb.ShippingFees.Add(new ShippingFee
            {
                RegionCode = "SECOND_TEST", RegionName = "Vùng thử B", FeeAmount = 30_000,
                CreatedAt = DateTime.UtcNow
            });
            await freshDb.SaveChangesAsync();
            // Preview-only fixture policy. Fees come from ShippingFees, not these aliases.
            var localities = new (string Name, string[] Aliases, string Code)[]
            {
                ("Quận 1", ["Quận 1"], "LOCAL_TEST"),
                ("Quận 3", ["Quận 3"], "SECOND_TEST"),
                ("Quận 4", ["Quận 4"], "SECOND_TEST"),
                ("Quận 5", ["Quận 5"], "SECOND_TEST"),
                ("Quận 6", ["Quận 6"], "SECOND_TEST"),
                ("Quận 7", ["Quận 7"], "SECOND_TEST"),
                ("Quận 8", ["Quận 8"], "SECOND_TEST"),
                ("Quận 10", ["Quận 10"], "SECOND_TEST"),
                ("Quận 11", ["Quận 11"], "SECOND_TEST"),
                ("Quận 12", ["Quận 12"], "SECOND_TEST"),
                ("TP. Thủ Đức", ["TP Thủ Đức", "Thủ Đức", "Quận 2", "Quận 9"], "SECOND_TEST"),
                ("Bình Thạnh", ["Bình Thạnh"], "SECOND_TEST"),
                ("Bình Tân", ["Bình Tân"], "SECOND_TEST"),
                ("Gò Vấp", ["Gò Vấp"], "SECOND_TEST"),
                ("Phú Nhuận", ["Phú Nhuận"], "SECOND_TEST"),
                ("Tân Bình", ["Tân Bình"], "SECOND_TEST"),
                ("Tân Phú", ["Tân Phú"], "SECOND_TEST"),
                ("Bình Chánh", ["Bình Chánh"], "SECOND_TEST"),
                ("Củ Chi", ["Củ Chi"], "SECOND_TEST"),
                ("Hóc Môn", ["Hóc Môn"], "SECOND_TEST"),
                ("Nhà Bè", ["Nhà Bè"], "SECOND_TEST"),
                ("Cần Giờ", ["Cần Giờ"], "SECOND_TEST")
            };
            var fixtureRules = new Dictionary<string, string?>();
            for (var i = 0; i < localities.Length; i++)
            {
                fixtureRules[$"Shipping:AddressRules:{i}:Code"] = localities[i].Code;
                fixtureRules[$"Shipping:AddressRules:{i}:Locality"] = localities[i].Name;
                for (var j = 0; j < localities[i].Aliases.Length; j++)
                    fixtureRules[$"Shipping:AddressRules:{i}:Clues:{j}"] = localities[i].Aliases[j];
            }
            builder.Configuration.AddInMemoryCollection(fixtureRules);
            Check("legacy province list has 63 unique options", LegacyVietnamProvinces.All.Count == 63 &&
                LegacyVietnamProvinces.All.Distinct(StringComparer.Ordinal).Count() == 63 &&
                LegacyVietnamProvinces.Contains("TP. Hồ Chí Minh") &&
                LegacyVietnamProvinces.Contains("Thừa Thiên Huế") &&
                !LegacyVietnamProvinces.Contains("Bangkok"));
            var developmentConfig = new ConfigurationBuilder()
                .AddJsonFile(Path.Combine(repository.FullName, "src", "IchigoPrinting", "appsettings.Development.json"))
                .Build();
            freshDb.ShippingFees.Add(new ShippingFee
            {
                RegionCode = "HCMC_PREVIEW", RegionName = "TP.HCM — phí thử nghiệm",
                FeeAmount = 20_000, CreatedAt = DateTime.UtcNow
            });
            await freshDb.SaveChangesAsync();
            var developmentResolver = new ShippingRegionResolver(developmentConfig);
            var developmentRegions = await freshDb.ShippingFees.AsNoTracking()
                .Select(row => new ShippingRegionChoice(row.RegionCode, row.RegionName, row.FeeAmount)).ToListAsync();
            Check("Development preview declares exactly 22 localities",
                developmentConfig.GetSection("Shipping:AddressRules").GetChildren().Count() == 22);
            foreach (var locality in localities)
                Check($"Development preview region and DB fee {locality.Name}",
                    locality.Aliases.All(alias =>
                    {
                        var resolution = developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                            $"123 Đường Mẫu, {alias}", developmentRegions);
                        return resolution.Status == "resolved" && resolution.Locality == locality.Name &&
                               resolution.Region?.Code == "HCMC_PREVIEW" && resolution.Region.FeeAmount == 20_000;
                    }));
            Check("Development preview rejects conflicting localities",
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Quận 1, Quận 10", developmentRegions).Status == "ambiguous");
            Check("Development preview requires a locality",
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu", developmentRegions).Status == "missing-district");
            Check("Development preview normalizes numeric district aliases without prefix collisions",
                new[] { ("Q1", "Quận 1"), ("Q10", "Quận 10"), ("Q.10", "Quận 10"),
                    ("Q11", "Quận 11"), ("Q12", "Quận 12") }.All(value =>
                    developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                        $"123 Đường Mẫu {value.Item1}", developmentRegions).Locality == value.Item2));
            Check("Development preview normalizes case accents commas and whitespace",
                developmentResolver.Resolve("tp ho chi minh", null,
                    " 123  Duong Mau   GO VAP ", developmentRegions).Locality == "Gò Vấp" &&
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Huyện Hóc Môn", developmentRegions).Locality == "Hóc Môn" &&
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu TP Thu Duc", developmentRegions).Locality == "TP. Thủ Đức");
            Check("Development preview keeps similarly named districts distinct",
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Bình Tân", developmentRegions).Locality == "Bình Tân" &&
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Bình Thạnh", developmentRegions).Locality == "Bình Thạnh" &&
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Tân Bình", developmentRegions).Locality == "Tân Bình" &&
                developmentResolver.Resolve("TP. Hồ Chí Minh", null,
                    "123 Đường Mẫu, Tân Phú", developmentRegions).Locality == "Tân Phú");
            var fixtureResolver = new ShippingRegionResolver(builder.Configuration);
            var fixtureRegions = await freshDb.ShippingFees.AsNoTracking()
                .Select(row => new ShippingRegionChoice(row.RegionCode, row.RegionName, row.FeeAmount)).ToListAsync();
            ShippingResolution ResolveFixture(string province, string address) =>
                fixtureResolver.Resolve(province, null, address, fixtureRegions);
            foreach (var locality in localities)
                Check($"preview locality mapping {locality.Name}", locality.Aliases.All(alias =>
                {
                    var result = ResolveFixture("TP. Hồ Chí Minh", $"123 Đường Mẫu, {alias}");
                    return result.Status == "resolved" && result.Region?.Code == locality.Code &&
                           result.Locality == locality.Name;
                }));
            Check("preview Q1 cannot capture Q10, Q11 or Q12",
                new[] { 10, 11, 12 }.All(number =>
                    ResolveFixture("TP. Hồ Chí Minh", $"123 Đường Mẫu, Quận {number}").Region?.Code == "SECOND_TEST"));
            Check("preview unsupported or disabled fee leaves locality unresolved",
                fixtureResolver.Resolve("TP. Hồ Chí Minh", null, "123 Nguyễn Huệ, Quận 7",
                    fixtureRegions.Where(region => region.Code != "SECOND_TEST").ToArray()).Status == "unknown");
            Check("unconfigured production resolver has no approved rules",
                !new ShippingRegionResolver(new ConfigurationBuilder().Build()).IsConfigured);
            var automaticOrders = new OrderService(freshDb, cart, protection, TimeProvider.System,
                NullLogger<OrderService>.Instance, fixtureResolver);
            var automaticPreview = await automaticOrders.GetPreviewAsync("customer-a", default);
            CheckoutInput AutomaticInput(string address, string province = "TP. Hồ Chí Minh")
            {
                var value = Input(automaticPreview.CheckoutToken);
                value.ProvinceOrCity = province;
                value.AddressLine = address;
                value.Ward = null;
                value.ShippingRegionCode = "LOCAL_TEST"; // tampered client hint
                return value;
            }
            var beforeInvalidAddress = await freshDb.Orders.CountAsync();
            var beforeInvalidCart = await freshDb.CartItems.CountAsync(row => row.UserId == "customer-a");
            Check("automatic checkout rejects missing and conflicting locality",
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("123 Nguyễn Huệ"), default)).Status == CheckoutStatus.InvalidRegion &&
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("123 Nguyễn Huệ, Quận 1, Quận 10"), default)).Status == CheckoutStatus.InvalidRegion);
            Check("checkout rejects empty, district-only and missing house number",
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput(""), default)).Status == CheckoutStatus.Invalid &&
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("Quận 1"), default)).Status == CheckoutStatus.Invalid &&
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("Nguyễn Huệ, Quận 1"), default)).Status == CheckoutStatus.Invalid);
            Check("automatic checkout rejects other province and invalid province",
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("123 Nguyễn Huệ, Quận 1", "Hà Nội"), default)).Status == CheckoutStatus.InvalidRegion &&
                (await automaticOrders.CreateAsync("customer-a", AutomaticInput("123 Nguyễn Huệ, Quận 1", "Fake Province"), default)).Status == CheckoutStatus.Invalid);
            Check("invalid address keeps order count and cart intact",
                await freshDb.Orders.CountAsync() == beforeInvalidAddress &&
                await freshDb.CartItems.CountAsync(row => row.UserId == "customer-a") == beforeInvalidCart);
            var automaticCreated = await automaticOrders.CreateAsync("customer-a",
                AutomaticInput("571/28 Cách Mạng Tháng 8, Q10"), default);
            var automaticSaved = await freshDb.Orders.AsNoTracking()
                .SingleOrDefaultAsync(row => row.Id == automaticCreated.OrderId);
            Check("automatic final POST overrides spoofed region and saves Q10 snapshot",
                automaticCreated.Status == CheckoutStatus.Created &&
                automaticSaved?.ShippingRegionCodeSnapshot == "SECOND_TEST" &&
                automaticSaved.ShippingFeeAmountSnapshot == 30_000 && automaticSaved.Ward == "" &&
                !await freshDb.CartItems.AnyAsync(row => row.UserId == "customer-a"));
            await AddReadyCartAsync("customer-a");
            Check("preview Q10 aliases resolve second database tariff",
                new[] { "Quận 10", "Q10", "Q.10", "Quan 10" }.All(alias =>
                    ResolveFixture("TP. Hồ Chí Minh", $"571/28 Cách Mạng Tháng 8, {alias}").Region?.FeeAmount == 30_000));
            Check("preview district 1 does not match district 10",
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ, Quận 1").Region?.FeeAmount == 88_000 &&
                ResolveFixture("TP. Hồ Chí Minh", "571/28 Cách Mạng Tháng 8, Quận 10").Region?.FeeAmount == 30_000);
            Check("preview no ward and optional ward resolve alike",
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ, Quận 1").Status == "resolved" &&
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ, Phường Bến Nghé, Quận 1").Status == "resolved");
            Check("preview unknown district and missing district stay unresolved",
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ, Quận 99").Status == "unknown" &&
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ").Status == "missing-district");
            Check("preview district alone and conflicting districts stay unresolved",
                ResolveFixture("TP. Hồ Chí Minh", "Quận 10").Status == "insufficient-address" &&
                ResolveFixture("TP. Hồ Chí Minh", "123 Nguyễn Huệ, Quận 1, Quận 10").Status == "ambiguous");
            Check("preview province context prevents cross-city tariff",
                ResolveFixture("Hà Nội", "123 Nguyễn Huệ, Quận 1").Status == "outside");
        }
        // Preview address tests replace cart rows; materialize their current files before the HTTP flow.
        if (args.Contains("--preview", StringComparer.Ordinal))
        {
            pendingFiles = await freshDb.DesignFiles.Where(file => file.CartItemId != null).ToListAsync();
            foreach (var file in pendingFiles)
            {
                file.StorageKey = Guid.NewGuid().ToString("N") + ".png";
                file.FileSize = png.Length;
                file.ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png));
                await File.WriteAllBytesAsync(Path.Combine(storageRoot, file.StorageKey), png);
            }
            await freshDb.SaveChangesAsync();
        }
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(CheckoutController).Assembly);
        builder.Services.AddAuthentication("Test")
            .AddScheme<AuthenticationSchemeOptions, CheckoutTestAuthHandler>("Test", null);
        builder.Services.AddOrderNotifications();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSingleton<IDataProtectionProvider>(_ => new EphemeralDataProtectionProvider());
        builder.Services.AddDbContext<AppDbContext>(settings =>
            settings.UseSqlite($"Data Source={freshPath};Foreign Keys=True"));
        builder.Services.AddScoped<ProductCatalog>();
        builder.Services.AddScoped<CartService>();
        builder.Services.AddScoped<OrderService>();
        builder.Services.AddScoped<QuoteVouchers>();
        builder.Services.AddScoped<QuotationService>();
        builder.Services.AddScoped<StaffOrderQueries>();
        builder.Services.AddScoped<OrderProgressService>();
        builder.Services.AddScoped<CustomerOrders>();
        builder.Services.AddScoped<DesignRevisions>();
        builder.Services.AddScoped<DesignStorage>();
        builder.Services.AddScoped<CartDesignService>();
        builder.Services.AddSingleton<CartAddRegistry>();
        builder.Services.AddIdentityCore<ApplicationUser>().AddRoles<Microsoft.AspNetCore.Identity.IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        builder.Services.AddSingleton<ShippingRegionResolver>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<BlogPosts>();
        var app = builder.Build();
        app.UseDeveloperExceptionPage();
        app.UseStaticFiles();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/test-login/{id}", (HttpContext context, string id, string? next) =>
        {
            if (id is not ("customer-a" or "customer-b")) return Results.NotFound();
            context.Response.Cookies.Append("CheckoutTestUser", id,
                new CookieOptions { HttpOnly = true, SameSite = SameSiteMode.Lax });
            var destination = next == "/Checkout" || next == "/Cart" ||
                (next?.StartsWith("/Checkout/Confirmation/", StringComparison.Ordinal) == true &&
                 int.TryParse(next[23..], out _)) ? next : "/Cart";
            return Results.Redirect(destination);
        });
        app.MapGet("/test-preview/reset/{scenario}", async (HttpContext context,
            AppDbContext fixtureDb, string scenario) =>
        {
            if (context.Request.Cookies["CheckoutTestUser"] != "customer-a")
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            if (scenario is not ("empty" or "single" or "multiple" or "missing-design"))
                return Results.NotFound();

            await using var transaction = await fixtureDb.Database.BeginTransactionAsync();
            var previous = await fixtureDb.CartItems.Where(row => row.UserId == "customer-a").ToListAsync();
            fixtureDb.CartItems.RemoveRange(previous);
            await fixtureDb.SaveChangesAsync();

            if (scenario != "empty")
            {
                var choices = scenario == "multiple"
                    ? new[] { (option.Id, 2, true, false), (fanOneSide.Id, 1, true, false),
                        (fanTwoSides.Id, 3, true, true) }
                    : new[] { (option.Id, 1, scenario == "single", false) };
                foreach (var (optionId, quantity, front, back) in choices)
                {
                    var line = new CartItem
                    {
                        UserId = "customer-a", ProductOptionId = optionId, Quantity = quantity,
                        CustomerNote = "Preview fixture", CreatedAt = DateTime.UtcNow
                    };
                    fixtureDb.CartItems.Add(line);
                    await fixtureDb.SaveChangesAsync();
                    foreach (var side in new[] { PrintSide.Front, PrintSide.Back })
                    {
                        if (side == PrintSide.Front && !front || side == PrintSide.Back && !back) continue;
                        fixtureDb.DesignFiles.Add(new DesignFile
                        {
                            CartItemId = line.Id, Side = side, VersionNumber = 1,
                            OriginalFileName = $"preview-{optionId}-{side}.png",
                            StorageKey = $"preview/fixture/{Guid.NewGuid():N}",
                            ContentType = "image/png", FileSize = 128,
                            ContentHash = $"fixture-{Guid.NewGuid():N}",
                            UploadedByUserId = "customer-a", UploadedAt = DateTime.UtcNow,
                            CreatedAt = DateTime.UtcNow, ReviewStatus = DesignReviewStatus.Pending
                        });
                    }
                }
                await fixtureDb.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return Results.Redirect("/Cart");
        });
        app.MapAreaControllerRoute("admin", "Admin", "Admin/{controller=Products}/{action=Index}/{id?}");
        app.MapAreaControllerRoute("staff-orders", "Staff", "Staff/{controller=Orders}/{action=Index}/{id?}");
        app.MapAreaControllerRoute("customer", "Customer", "Customer/{controller=Orders}/{action=Index}/{id?}");
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
        await app.StartAsync();
        try
        {
            using (var scope = app.Services.CreateScope())
            {
                var runtimeOrders = scope.ServiceProvider.GetRequiredService<OrderService>();
                var runtimeDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var runtimeStorage = scope.ServiceProvider.GetRequiredService<DesignStorage>();
                var physical = await runtimeDb.DesignFiles.AsNoTracking()
                    .Where(file => file.CartItemId != null && file.UploadedByUserId == "customer-a")
                    .OrderByDescending(file => file.Id).FirstAsync();
                var physicalPath = runtimeStorage.ResolvePath(physical.StorageKey)!;
                Check("runtime checkout accepts present file and matching hash",
                    (await runtimeOrders.GetPreviewAsync("customer-a", default)).Blockers.Count == 0);
                var heldPath = physicalPath + ".held";
                File.Move(physicalPath, heldPath);
                try
                {
                    var blocked = await runtimeOrders.GetPreviewAsync("customer-a", default);
                    Check("missing physical file blocks checkout",
                        blocked.Blockers.Any(reason => reason.Contains("vật lý")) &&
                        (await runtimeOrders.CreateAsync("customer-a", Input(blocked.CheckoutToken), default))
                            .Status == CheckoutStatus.MissingDesign);
                }
                finally { File.Move(heldPath, physicalPath); }
            }
            using (var scope = app.Services.CreateScope())
            {
                var runtimeDb = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var runtimeStorage = scope.ServiceProvider.GetRequiredService<DesignStorage>();
                var reupload = new DesignRevisions(runtimeDb, runtimeStorage, TimeProvider.System);

                async Task<(Order Order, OrderItem Item, OrderItemRevision Revision,
                    DesignFile Front, DesignFile? Back)> CreateReuploadFixtureAsync(bool twoSided, string code)
                {
                    var fixtureOrder = new Order
                    {
                        OrderCode = code, UserId = "customer-a", CheckoutToken = Guid.NewGuid().ToString("N"),
                        RecipientName = "Reupload Customer", PhoneNumber = "0900000000", Email = "a@example.test",
                        ProvinceOrCity = "Test City", Ward = "Test Ward", AddressLine = "1 Test Road",
                        ShippingRegionCodeSnapshot = "LOCAL_TEST", ShippingFeeAmountSnapshot = 20_000,
                        Status = OrderStatus.RevisionRequired, CreatedAt = now
                    };
                    runtimeDb.Orders.Add(fixtureOrder);
                    await runtimeDb.SaveChangesAsync();
                    var fixtureItem = new OrderItem
                    {
                        OrderId = fixtureOrder.Id, ProductId = fan.Id, CreatedAt = now
                    };
                    runtimeDb.OrderItems.Add(fixtureItem);
                    await runtimeDb.SaveChangesAsync();
                    var fixtureRevision = new OrderItemRevision
                    {
                        OrderItemId = fixtureItem.Id, ProductId = fan.Id,
                        ProductOptionId = twoSided ? fanTwoSides.Id : fanOneSide.Id,
                        RevisionNumber = 1, ProductNameSnapshot = fan.Name,
                        SizeSnapshot = twoSided ? fanTwoSides.Size : fanOneSide.Size,
                        MaterialSnapshot = twoSided ? fanTwoSides.Material : fanOneSide.Material,
                        PrintSidesSnapshot = twoSided ? 2 : 1, ReferenceUnitPriceSnapshot = 90_000,
                        Quantity = 1, ReviewStatus = DesignReviewStatus.Rejected,
                        RejectionReason = "Thiết kế mặt trước cần chỉnh sửa.",
                        ReviewedByUserId = "customer-a", ReviewedAt = now.AddDays(-1),
                        CreatedByUserId = "customer-a", CreatedAt = now.AddDays(-2)
                    };
                    runtimeDb.OrderItemRevisions.Add(fixtureRevision);
                    await runtimeDb.SaveChangesAsync();
                    var sharedKey = Guid.NewGuid().ToString("N") + ".png";
                    await File.WriteAllBytesAsync(runtimeStorage.ResolvePath(sharedKey)!, png);
                    var oldFront = new DesignFile
                    {
                        OrderItemRevisionId = fixtureRevision.Id, Side = PrintSide.Front, VersionNumber = 1,
                        OriginalFileName = "rejected-front.png", StorageKey = Guid.NewGuid().ToString("N") + ".png",
                        ContentType = "image/png", FileSize = png.Length,
                        ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                        ReviewStatus = DesignReviewStatus.Rejected, RejectionReason = "Thiết kế mặt trước cần chỉnh sửa.",
                        UploadedByUserId = "customer-a", ReviewedByUserId = "customer-a",
                        UploadedAt = now.AddDays(-2), ReviewedAt = now.AddDays(-1), CreatedAt = now.AddDays(-2)
                    };
                    DesignFile? oldBack = null;
                    if (twoSided)
                        oldBack = new DesignFile
                        {
                            OrderItemRevisionId = fixtureRevision.Id, Side = PrintSide.Back, VersionNumber = 1,
                            OriginalFileName = "approved-back.png", StorageKey = sharedKey,
                            ContentType = "image/png", FileSize = png.Length,
                            ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                            ReviewStatus = DesignReviewStatus.Approved, UploadedByUserId = "customer-a",
                            ReviewedByUserId = "customer-a", UploadedAt = now.AddDays(-2),
                            ReviewedAt = now.AddDays(-1), CreatedAt = now.AddDays(-2)
                        };
                    runtimeDb.DesignFiles.Add(oldFront);
                    if (oldBack is not null) runtimeDb.DesignFiles.Add(oldBack);
                    runtimeDb.OrderStatusHistory.Add(new OrderStatusHistory
                    {
                        OrderId = fixtureOrder.Id, PreviousStatus = OrderStatus.PendingReview,
                        NewStatus = OrderStatus.RevisionRequired, ChangedByUserId = "customer-a",
                        ChangedAt = now.AddDays(-1), Note = "Test fixture: reupload required."
                    });
                    await runtimeDb.SaveChangesAsync();
                    return (fixtureOrder, fixtureItem, fixtureRevision, oldFront, oldBack);
                }

                var successfulFixture = await CreateReuploadFixtureAsync(true, "ICH-20261213-901");
                var oldReviewTime = successfulFixture.Back!.ReviewedAt;
                var oldRejectionReason = successfulFixture.Front.RejectionReason;
                var oldHistoryCount = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == successfulFixture.Order.Id);
                var oldQuote = new Quote
                {
                    OrderId = successfulFixture.Order.Id, VersionNumber = 1, Status = QuoteStatus.Sent,
                    Subtotal = 150_000, DiscountAmount = 0, ShippingRegionCodeSnapshot = "LOCAL_TEST",
                    ShippingFeeAmount = 20_000, TotalAmount = 170_000,
                    CreatedByUserId = "customer-a", CreatedAt = now.AddDays(-1), SentAt = now.AddDays(-1)
                };
                runtimeDb.Quotes.Add(oldQuote);
                await runtimeDb.SaveChangesAsync();
                using var uploadStream = new MemoryStream(png);
                var replacementFront = new FormFile(uploadStream, 0, png.Length, "FrontFile", "replacement-front.png")
                {
                    Headers = new HeaderDictionary(), ContentType = "image/png"
                };
                var reuploadResult = await reupload.ReuploadAsync("customer-a", successfulFixture.Order.Id,
                    [new DesignReuploadItem { OrderItemId = successfulFixture.Item.Id, FrontFile = replacementFront }], default);
                runtimeDb.ChangeTracker.Clear();
                var oldRevisionAfter = await runtimeDb.OrderItemRevisions.AsNoTracking().SingleAsync(revision =>
                    revision.Id == successfulFixture.Revision.Id);
                var oldFrontAfter = await runtimeDb.DesignFiles.AsNoTracking().SingleAsync(file =>
                    file.Id == successfulFixture.Front.Id);
                var oldBackAfter = await runtimeDb.DesignFiles.AsNoTracking().SingleAsync(file =>
                    file.Id == successfulFixture.Back.Id);
                var newRevision = await runtimeDb.OrderItemRevisions.AsNoTracking().SingleAsync(revision =>
                    revision.OrderItemId == successfulFixture.Item.Id && revision.RevisionNumber == 2);
                var newFiles = await runtimeDb.DesignFiles.AsNoTracking()
                    .Where(file => file.OrderItemRevisionId == newRevision.Id).ToListAsync();
                var newFront = newFiles.Single(file => file.Side == PrintSide.Front);
                var newBack = newFiles.Single(file => file.Side == PrintSide.Back);
                reuploadOldBackFileId = oldBackAfter.Id;
                reuploadNewBackFileId = newBack.Id;
                reuploadOrderId = successfulFixture.Order.Id;
                var updatedOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == successfulFixture.Order.Id);
                var reuploadSupersededQuote = await runtimeDb.Quotes.AsNoTracking().SingleAsync(row => row.Id == oldQuote.Id);
                var reuploadHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .Where(row => row.OrderId == successfulFixture.Order.Id).ToListAsync();
                Check("two-sided reupload of one face creates independent latest revision",
                    reuploadResult == DesignReuploadOutcome.Success && newRevision.RevisionNumber == 2 &&
                    newFiles.Count == 2);
                Check("reused face starts Pending with no inherited review metadata",
                    newBack.ReviewStatus == DesignReviewStatus.Pending && newBack.ReviewedByUserId is null &&
                    newBack.ReviewedAt is null && newBack.RejectionReason is null &&
                    newBack.StorageKey == oldBackAfter.StorageKey);
                Check("all files in new revision start Pending without review metadata",
                    newFiles.All(file => file.ReviewStatus == DesignReviewStatus.Pending &&
                        file.ReviewedByUserId is null && file.ReviewedAt is null && file.RejectionReason is null));
                Check("uploaded and reused files use their owning revision number",
                    newFiles.All(file => file.VersionNumber == newRevision.RevisionNumber));
                Check("old revision and its files retain review outcomes and metadata",
                    oldRevisionAfter.ReviewStatus == DesignReviewStatus.Rejected &&
                    oldRevisionAfter.ReviewedByUserId == "customer-a" &&
                    oldRevisionAfter.ReviewedAt == now.AddDays(-1) &&
                    oldRevisionAfter.RejectionReason == "Thiết kế mặt trước cần chỉnh sửa." &&
                    oldFrontAfter.ReviewStatus == DesignReviewStatus.Rejected &&
                    oldFrontAfter.ReviewedByUserId == "customer-a" &&
                    oldFrontAfter.ReviewedAt == now.AddDays(-1) && oldFrontAfter.RejectionReason == oldRejectionReason &&
                    oldBackAfter.ReviewStatus == DesignReviewStatus.Approved &&
                    oldBackAfter.ReviewedByUserId == "customer-a" && oldBackAfter.ReviewedAt == oldReviewTime &&
                    oldFrontAfter.VersionNumber == 1 && oldBackAfter.VersionNumber == 1);
                Check("reupload supersedes active quote and returns Order to PendingReview",
                    updatedOrder.Status == OrderStatus.PendingReview && reuploadSupersededQuote.Status == QuoteStatus.Superseded &&
                    reuploadSupersededQuote.SupersededAt is not null &&
                    reuploadHistory.Count == oldHistoryCount + 1 &&
                    reuploadHistory.Last().PreviousStatus == OrderStatus.RevisionRequired &&
                    reuploadHistory.Last().NewStatus == OrderStatus.PendingReview);
                freshDb.ChangeTracker.Clear();
                var quotesBeforePendingRevision = await freshDb.Quotes.CountAsync(row => row.OrderId == reuploadOrderId);
                var quoteForPendingRevision = await quotationService.SaveAndSendAsync(reuploadOrderId,
                    "customer-a", QuoteForm(successfulFixture.Item), default);
                Check("F24 rejects quote against the latest reuploaded revision while it is Pending",
                    quoteForPendingRevision == QuoteSaveStatus.NotEligible &&
                    await freshDb.Quotes.CountAsync(row => row.OrderId == reuploadOrderId) == quotesBeforePendingRevision);

                var rollbackFixture = await CreateReuploadFixtureAsync(false, "ICH-20261213-902");
                var filesBeforeRollback = Directory.GetFiles(runtimeStorage.Root).Select(Path.GetFileName)
                    .Order(StringComparer.Ordinal).ToArray();
                await runtimeDb.Database.ExecuteSqlRawAsync("""
                    CREATE TRIGGER f23_reupload_test_abort BEFORE INSERT ON DesignFiles
                    BEGIN SELECT RAISE(ABORT, 'forced F23 reupload failure'); END;
                    """);
                var rollbackTriggered = false;
                try
                {
                    using var rollbackUploadStream = new MemoryStream(png);
                    var rollbackUpload = new FormFile(rollbackUploadStream, 0, png.Length, "FrontFile", "rollback-front.png")
                    {
                        Headers = new HeaderDictionary(), ContentType = "image/png"
                    };
                    await reupload.ReuploadAsync("customer-a", rollbackFixture.Order.Id,
                        [new DesignReuploadItem { OrderItemId = rollbackFixture.Item.Id, FrontFile = rollbackUpload }], default);
                }
                catch (DbUpdateException) { rollbackTriggered = true; }
                finally
                {
                    await runtimeDb.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS f23_reupload_test_abort");
                }
                runtimeDb.ChangeTracker.Clear();
                var rollbackOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == rollbackFixture.Order.Id);
                var rollbackRevisionCount = await runtimeDb.OrderItemRevisions.CountAsync(row =>
                    row.OrderItemId == rollbackFixture.Item.Id);
                var rollbackFileCount = await runtimeDb.DesignFiles.CountAsync(row =>
                    row.OrderItemRevisionId.HasValue && runtimeDb.OrderItemRevisions.Any(revision =>
                        revision.Id == row.OrderItemRevisionId && revision.OrderItemId == rollbackFixture.Item.Id));
                var rollbackHistoryCount = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == rollbackFixture.Order.Id);
                var filesAfterRollback = Directory.GetFiles(runtimeStorage.Root).Select(Path.GetFileName)
                    .Order(StringComparer.Ordinal).ToArray();
                Check("mid-transaction reupload failure leaves no partial revision, files, history or storage",
                    rollbackTriggered && rollbackOrder.Status == OrderStatus.RevisionRequired &&
                    rollbackRevisionCount == 1 && rollbackFileCount == 1 && rollbackHistoryCount == 1 &&
                    filesBeforeRollback.SequenceEqual(filesAfterRollback, StringComparer.Ordinal));

                async Task<(Order Order, OrderItem Item, OrderItemRevision Revision,
                    DesignFile Front, DesignFile? Back)> CreateReviewFixtureAsync(bool twoSided, string code)
                {
                    var fixtureOrder = new Order
                    {
                        OrderCode = code, UserId = "customer-a", CheckoutToken = Guid.NewGuid().ToString("N"),
                        RecipientName = "Review Customer", PhoneNumber = "0900000000", Email = "a@example.test",
                        ProvinceOrCity = "Test City", Ward = "Test Ward", AddressLine = "1 Test Road",
                        ShippingRegionCodeSnapshot = "LOCAL_TEST", ShippingFeeAmountSnapshot = 20_000,
                        Status = OrderStatus.PendingReview, CreatedAt = now
                    };
                    runtimeDb.Orders.Add(fixtureOrder);
                    await runtimeDb.SaveChangesAsync();
                    var fixtureItem = new OrderItem { OrderId = fixtureOrder.Id, ProductId = fan.Id, CreatedAt = now };
                    runtimeDb.OrderItems.Add(fixtureItem);
                    await runtimeDb.SaveChangesAsync();
                    var fixtureRevision = new OrderItemRevision
                    {
                        OrderItemId = fixtureItem.Id, ProductId = fan.Id,
                        ProductOptionId = twoSided ? fanTwoSides.Id : fanOneSide.Id,
                        RevisionNumber = 1, ProductNameSnapshot = fan.Name,
                        SizeSnapshot = twoSided ? fanTwoSides.Size : fanOneSide.Size,
                        MaterialSnapshot = twoSided ? fanTwoSides.Material : fanOneSide.Material,
                        PrintSidesSnapshot = twoSided ? 2 : 1, ReferenceUnitPriceSnapshot = 90_000,
                        Quantity = 1, ReviewStatus = DesignReviewStatus.Pending,
                        CreatedByUserId = "customer-a", CreatedAt = now
                    };
                    runtimeDb.OrderItemRevisions.Add(fixtureRevision);
                    await runtimeDb.SaveChangesAsync();
                    var frontFile = new DesignFile
                    {
                        OrderItemRevisionId = fixtureRevision.Id, Side = PrintSide.Front, VersionNumber = 1,
                        OriginalFileName = "pending-front.png", StorageKey = Guid.NewGuid().ToString("N") + ".png",
                        ContentType = "image/png", FileSize = png.Length,
                        ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                        ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = "customer-a",
                        UploadedAt = now, CreatedAt = now
                    };
                    DesignFile? backFile = null;
                    if (twoSided)
                        backFile = new DesignFile
                        {
                            OrderItemRevisionId = fixtureRevision.Id, Side = PrintSide.Back, VersionNumber = 1,
                            OriginalFileName = "pending-back.png", StorageKey = Guid.NewGuid().ToString("N") + ".png",
                            ContentType = "image/png", FileSize = png.Length,
                            ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                            ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = "customer-a",
                            UploadedAt = now, CreatedAt = now
                        };
                    runtimeDb.DesignFiles.Add(frontFile);
                    if (backFile is not null) runtimeDb.DesignFiles.Add(backFile);
                    runtimeDb.OrderStatusHistory.Add(new OrderStatusHistory
                    {
                        OrderId = fixtureOrder.Id, PreviousStatus = null,
                        NewStatus = OrderStatus.PendingReview, ChangedByUserId = "customer-a",
                        ChangedAt = now, Note = "Test fixture: pending review."
                    });
                    await runtimeDb.SaveChangesAsync();
                    return (fixtureOrder, fixtureItem, fixtureRevision, frontFile, backFile);
                }

                var reviewFixture = await CreateReviewFixtureAsync(true, "ICH-20261213-903");
                var reviewHistoryCount = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == reviewFixture.Order.Id);
                Check("file linked to another order is not reviewable",
                    await reupload.ReviewFileAsync("staff-test", successfulFixture.Order.Id,
                        reviewFixture.Front.Id, true, null, default) == DesignReviewOutcome.NotFound);
                Check("Customer cannot invoke design review service",
                    await reupload.ReviewFileAsync("customer-a", reviewFixture.Order.Id,
                        reviewFixture.Front.Id, true, null, default) == DesignReviewOutcome.NotAuthorized);
                var oneSideReviewFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-904");
                var unexpectedBack = new DesignFile
                {
                    OrderItemRevisionId = oneSideReviewFixture.Revision.Id, Side = PrintSide.Back,
                    VersionNumber = 1, OriginalFileName = "unexpected-back.png",
                    StorageKey = Guid.NewGuid().ToString("N") + ".png", ContentType = "image/png",
                    FileSize = png.Length,
                    ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                    ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = "customer-a",
                    UploadedAt = now, CreatedAt = now
                };
                runtimeDb.DesignFiles.Add(unexpectedBack);
                await runtimeDb.SaveChangesAsync();
                Check("non-required back face cannot receive a review decision on one-sided revision",
                    await reupload.ReviewFileAsync("staff-test", oneSideReviewFixture.Order.Id,
                        unexpectedBack.Id, true, null, default) == DesignReviewOutcome.NotRequired);

                var missingReasonRejected = false;
                try
                {
                    await reupload.ReviewFileAsync("staff-test", reviewFixture.Order.Id,
                        reviewFixture.Front.Id, false, "  ", default);
                }
                catch (DesignValidationException) { missingReasonRejected = true; }
                Check("reject requires a non-empty reason", missingReasonRejected);
                var frontApproved = await reupload.ReviewFileAsync("staff-test", reviewFixture.Order.Id,
                    reviewFixture.Front.Id, true, null, default);
                runtimeDb.ChangeTracker.Clear();
                var partiallyReviewedRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == reviewFixture.Revision.Id);
                var reviewedFront = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == reviewFixture.Front.Id);
                Check("approving Front records reviewer/time while two-sided revision remains Pending",
                    frontApproved == DesignReviewOutcome.Success &&
                    reviewedFront.ReviewStatus == DesignReviewStatus.Approved &&
                    reviewedFront.ReviewedByUserId == "staff-test" && reviewedFront.ReviewedAt is not null &&
                    partiallyReviewedRevision.ReviewStatus == DesignReviewStatus.Pending &&
                    partiallyReviewedRevision.ReviewedByUserId is null);
                freshDb.ChangeTracker.Clear();
                var quotesBeforeIncompleteReview = await freshDb.Quotes.CountAsync(row =>
                    row.OrderId == reviewFixture.Order.Id);
                var incompleteQuoteResult = await quotationService.SaveAndSendAsync(reviewFixture.Order.Id,
                    "customer-a", QuoteForm(reviewFixture.Item), default);
                Check("F24 refuses quote while a required design face is not Approved",
                    incompleteQuoteResult == QuoteSaveStatus.NotEligible &&
                    await freshDb.Quotes.CountAsync(row => row.OrderId == reviewFixture.Order.Id) ==
                    quotesBeforeIncompleteReview);
                var backApproved = await reupload.ReviewFileAsync("staff-test", reviewFixture.Order.Id,
                    reviewFixture.Back!.Id, true, null, default);
                runtimeDb.ChangeTracker.Clear();
                var fullyReviewedRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == reviewFixture.Revision.Id);
                var approvedOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == reviewFixture.Order.Id);
                var historyAfterApproval = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == reviewFixture.Order.Id);
                Check("approving Back completes revision without adding OrderStatusHistory",
                    backApproved == DesignReviewOutcome.Success &&
                    fullyReviewedRevision.ReviewStatus == DesignReviewStatus.Approved &&
                    fullyReviewedRevision.ReviewedByUserId == "staff-test" &&
                    fullyReviewedRevision.ReviewedAt is not null && approvedOrder.Status == OrderStatus.PendingReview &&
                    historyAfterApproval == reviewHistoryCount);
                freshDb.ChangeTracker.Clear();
                var completeQuoteResult = await quotationService.SaveAndSendAsync(reviewFixture.Order.Id,
                    "customer-a", QuoteForm(reviewFixture.Item), default);
                Check("F24 can send quote after latest revision and required faces are Approved",
                    completeQuoteResult == QuoteSaveStatus.Success &&
                    await freshDb.Quotes.AnyAsync(row => row.OrderId == reviewFixture.Order.Id &&
                        row.Status == QuoteStatus.Sent));

                var rejectedFixture = await CreateReviewFixtureAsync(true, "ICH-20261213-905");
                rejectedFixture.Revision.ReviewStatus = DesignReviewStatus.Approved;
                rejectedFixture.Revision.ReviewedByUserId = "customer-a";
                rejectedFixture.Revision.ReviewedAt = now.AddMinutes(-2);
                rejectedFixture.Front.ReviewStatus = DesignReviewStatus.Approved;
                rejectedFixture.Front.ReviewedByUserId = "customer-a";
                rejectedFixture.Front.ReviewedAt = now.AddMinutes(-2);
                rejectedFixture.Back!.ReviewStatus = DesignReviewStatus.Approved;
                rejectedFixture.Back.ReviewedByUserId = "customer-a";
                rejectedFixture.Back.ReviewedAt = now.AddMinutes(-2);
                await runtimeDb.SaveChangesAsync();
                var rejectedLatestRevision = new OrderItemRevision
                {
                    OrderItemId = rejectedFixture.Item.Id, ProductId = fan.Id,
                    ProductOptionId = fanTwoSides.Id, RevisionNumber = 2,
                    ProductNameSnapshot = fan.Name, SizeSnapshot = fanTwoSides.Size,
                    MaterialSnapshot = fanTwoSides.Material, PrintSidesSnapshot = 2,
                    ReferenceUnitPriceSnapshot = 90_000, Quantity = 1,
                    ReviewStatus = DesignReviewStatus.Pending,
                    CreatedByUserId = "customer-a", CreatedAt = now
                };
                runtimeDb.OrderItemRevisions.Add(rejectedLatestRevision);
                await runtimeDb.SaveChangesAsync();
                var rejectedLatestFile = new DesignFile
                {
                    OrderItemRevisionId = rejectedLatestRevision.Id, Side = PrintSide.Front,
                    VersionNumber = 2, OriginalFileName = "newest-front.png",
                    StorageKey = Guid.NewGuid().ToString("N") + ".png", ContentType = "image/png",
                    FileSize = png.Length,
                    ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                    ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = "customer-a",
                    UploadedAt = now, CreatedAt = now
                };
                var rejectedLatestBack = new DesignFile
                {
                    OrderItemRevisionId = rejectedLatestRevision.Id, Side = PrintSide.Back,
                    VersionNumber = 2, OriginalFileName = "newest-back.png",
                    StorageKey = Guid.NewGuid().ToString("N") + ".png", ContentType = "image/png",
                    FileSize = png.Length,
                    ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                    ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = "customer-a",
                    UploadedAt = now, CreatedAt = now
                };
                runtimeDb.DesignFiles.AddRange(rejectedLatestFile, rejectedLatestBack);
                await runtimeDb.SaveChangesAsync();
                var oldRejectedLatestBackStorageKey = rejectedLatestBack.StorageKey;
                var rejectedBackPath = runtimeStorage.ResolvePath(rejectedLatestBack.StorageKey)!;
                await File.WriteAllBytesAsync(rejectedBackPath, png);
                var rejectHistoryBefore = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == rejectedFixture.Order.Id);
                var rejectedOrderTokenBefore = rejectedFixture.Order.ConcurrencyToken;
                var rejectedResult = await reupload.ReviewFileAsync("admin-test", rejectedFixture.Order.Id,
                    rejectedLatestFile.Id, false, "  Màu in chưa đúng  ", default);
                runtimeDb.ChangeTracker.Clear();
                var rejectedFile = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedLatestFile.Id);
                var rejectedRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedLatestRevision.Id);
                var approvedOldRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedFixture.Revision.Id);
                var rejectedOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedFixture.Order.Id);
                var rejectHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .Where(row => row.OrderId == rejectedFixture.Order.Id).OrderBy(row => row.Id).ToListAsync();
                Check("reject moves Order to RevisionRequired and records status history atomically",
                    rejectedResult == DesignReviewOutcome.Success &&
                    rejectedFile.ReviewStatus == DesignReviewStatus.Rejected &&
                    rejectedFile.RejectionReason == "Màu in chưa đúng" &&
                    rejectedFile.ReviewedByUserId == "admin-test" && rejectedFile.ReviewedAt is not null &&
                    rejectedRevision.ReviewStatus == DesignReviewStatus.Rejected &&
                    rejectedRevision.ReviewedByUserId == "admin-test" && rejectedRevision.ReviewedAt is not null &&
                    rejectedRevision.RejectionReason == "Màu in chưa đúng" &&
                    approvedOldRevision.ReviewStatus == DesignReviewStatus.Approved &&
                    rejectedOrder.Status == OrderStatus.RevisionRequired &&
                    rejectHistory.Count == rejectHistoryBefore + 1 &&
                    rejectHistory.Last().PreviousStatus == OrderStatus.PendingReview &&
                    rejectHistory.Last().NewStatus == OrderStatus.RevisionRequired &&
                    rejectHistory.Last().ChangedByUserId == "admin-test" &&
                    rejectHistory.Last().ChangedAt == rejectedFile.ReviewedAt &&
                    rejectedOrder.ConcurrencyToken != rejectedOrderTokenBefore);
                Check("review is rejected after Order enters RevisionRequired",
                    await reupload.ReviewFileAsync("staff-test", rejectedFixture.Order.Id,
                        rejectedLatestBack.Id, true, null, default) == DesignReviewOutcome.NotEligible);

                using var rejectedReuploadStream = new MemoryStream(png);
                var rejectedReplacementFront = new FormFile(rejectedReuploadStream, 0, png.Length,
                    "FrontFile", "reuploaded-front.png")
                {
                    Headers = new HeaderDictionary(), ContentType = "image/png"
                };
                var reuploadAfterReject = await reupload.ReuploadAsync("customer-a", rejectedFixture.Order.Id,
                    [new DesignReuploadItem
                    {
                        OrderItemId = rejectedFixture.Item.Id, FrontFile = rejectedReplacementFront
                    }], default);
                runtimeDb.ChangeTracker.Clear();
                var latestAfterRejectReupload = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.OrderItemId == rejectedFixture.Item.Id && row.RevisionNumber == 3);
                var oldRejectedRevisionAfterReupload = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedLatestRevision.Id);
                var oldRejectedFrontAfterReupload = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedLatestFile.Id);
                var latestAfterRejectFiles = await runtimeDb.DesignFiles.AsNoTracking()
                    .Where(row => row.OrderItemRevisionId == latestAfterRejectReupload.Id).ToListAsync();
                var oldRejectedLatestBackAfterReupload = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedLatestBack.Id);
                var orderAfterRejectReupload = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectedFixture.Order.Id);
                var historyAfterRejectReupload = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .Where(row => row.OrderId == rejectedFixture.Order.Id).OrderBy(row => row.Id).ToListAsync();
                Check("Customer can reupload after rejection and Order returns to PendingReview with history",
                    reuploadAfterReject == DesignReuploadOutcome.Success &&
                    orderAfterRejectReupload.Status == OrderStatus.PendingReview &&
                    historyAfterRejectReupload.Count == rejectHistoryBefore + 2 &&
                    historyAfterRejectReupload[^1].PreviousStatus == OrderStatus.RevisionRequired &&
                    historyAfterRejectReupload[^1].NewStatus == OrderStatus.PendingReview &&
                    historyAfterRejectReupload[^1].ChangedByUserId == "customer-a");
                Check("reupload preserves rejected revision metadata and creates independent Pending files",
                    oldRejectedRevisionAfterReupload.ReviewStatus == DesignReviewStatus.Rejected &&
                    oldRejectedRevisionAfterReupload.ReviewedByUserId == "admin-test" &&
                    oldRejectedRevisionAfterReupload.RejectionReason == "Màu in chưa đúng" &&
                    oldRejectedFrontAfterReupload.ReviewStatus == DesignReviewStatus.Rejected &&
                    oldRejectedFrontAfterReupload.ReviewedByUserId == "admin-test" &&
                    oldRejectedFrontAfterReupload.RejectionReason == "Màu in chưa đúng" &&
                    latestAfterRejectReupload.ReviewStatus == DesignReviewStatus.Pending &&
                    latestAfterRejectFiles.Count == 2 &&
                    latestAfterRejectFiles.All(file => file.ReviewStatus == DesignReviewStatus.Pending &&
                        file.ReviewedByUserId is null && file.ReviewedAt is null && file.RejectionReason is null) &&
                    latestAfterRejectFiles.Single(file => file.Side == PrintSide.Back).StorageKey ==
                    oldRejectedLatestBackStorageKey &&
                    oldRejectedLatestBackAfterReupload.ReviewStatus == DesignReviewStatus.Pending);

                var quoteRejectedFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-909");
                quoteRejectedFixture.Revision.ReviewStatus = DesignReviewStatus.Approved;
                quoteRejectedFixture.Revision.ReviewedByUserId = "customer-a";
                quoteRejectedFixture.Revision.ReviewedAt = now.AddMinutes(-2);
                quoteRejectedFixture.Front.ReviewStatus = DesignReviewStatus.Approved;
                quoteRejectedFixture.Front.ReviewedByUserId = "customer-a";
                quoteRejectedFixture.Front.ReviewedAt = now.AddMinutes(-2);
                await runtimeDb.SaveChangesAsync();
                var quoteRejectedLatest = new OrderItemRevision
                {
                    OrderItemId = quoteRejectedFixture.Item.Id, ProductId = fan.Id,
                    ProductOptionId = fanOneSide.Id, RevisionNumber = 2,
                    ProductNameSnapshot = fan.Name, SizeSnapshot = fanOneSide.Size,
                    MaterialSnapshot = fanOneSide.Material, PrintSidesSnapshot = 1,
                    ReferenceUnitPriceSnapshot = 90_000, Quantity = 1,
                    ReviewStatus = DesignReviewStatus.Rejected, RejectionReason = "Thiết kế cần sửa.",
                    ReviewedByUserId = "customer-a", ReviewedAt = now,
                    CreatedByUserId = "customer-a", CreatedAt = now
                };
                runtimeDb.OrderItemRevisions.Add(quoteRejectedLatest);
                await runtimeDb.SaveChangesAsync();
                runtimeDb.DesignFiles.Add(new DesignFile
                {
                    OrderItemRevisionId = quoteRejectedLatest.Id, Side = PrintSide.Front, VersionNumber = 2,
                    OriginalFileName = "rejected-latest.png", StorageKey = Guid.NewGuid().ToString("N") + ".png",
                    ContentType = "image/png", FileSize = png.Length,
                    ContentHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png)),
                    ReviewStatus = DesignReviewStatus.Rejected, RejectionReason = "Thiết kế cần sửa.",
                    UploadedByUserId = "customer-a", ReviewedByUserId = "customer-a",
                    UploadedAt = now, ReviewedAt = now, CreatedAt = now
                });
                await runtimeDb.SaveChangesAsync();
                freshDb.ChangeTracker.Clear();
                var quotesBeforeRejectedLatest = await freshDb.Quotes.CountAsync(row =>
                    row.OrderId == quoteRejectedFixture.Order.Id);
                var quoteForRejectedLatest = await quotationService.SaveAndSendAsync(quoteRejectedFixture.Order.Id,
                    "customer-a", QuoteForm(quoteRejectedFixture.Item), default);
                Check("F24 rejects Quote when newest revision is Rejected despite older Approved revision",
                    quoteForRejectedLatest == QuoteSaveStatus.NotEligible &&
                    await freshDb.Quotes.CountAsync(row => row.OrderId == quoteRejectedFixture.Order.Id) ==
                    quotesBeforeRejectedLatest);

                var raceFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-906");
                // SQLite serializes these transactions before both can retain the same Pending snapshot.
                // This gate aligns invocation start only; it does not claim a stale-snapshot write race.
                var reviewRaceGate = new ConcurrentStartBarrier(expectedRequests: 2);
                await using var raceDbA = new AppDbContext(freshOptions);
                await using var raceDbB = new AppDbContext(freshOptions);
                var raceServiceA = new DesignRevisions(raceDbA, runtimeStorage, TimeProvider.System);
                var raceServiceB = new DesignRevisions(raceDbB, runtimeStorage, TimeProvider.System);
                async Task<DesignReviewOutcome> StartCompetingReviewAsync(
                    DesignRevisions service, string reviewerId, bool approve, string? reason)
                {
                    await reviewRaceGate.ArriveAndWaitAsync();
                    return await service.ReviewFileAsync(reviewerId, raceFixture.Order.Id,
                        raceFixture.Front.Id, approve, reason, default);
                }
                var raceResults = await Task.WhenAll(
                    StartCompetingReviewAsync(raceServiceA, "staff-test", true, null),
                    StartCompetingReviewAsync(raceServiceB, "admin-test", false, "Cần chỉnh sửa"));
                runtimeDb.ChangeTracker.Clear();
                var raceFile = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == raceFixture.Front.Id);
                var raceOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == raceFixture.Order.Id);
                var raceHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .Where(row => row.OrderId == raceFixture.Order.Id).OrderBy(row => row.Id).ToListAsync();
                var reviewWinner = raceResults[0] == DesignReviewOutcome.Success ? "staff-test" :
                    raceResults[1] == DesignReviewOutcome.Success ? "admin-test" : null;
                Check("review invocation start gate releases both calls (not a same-snapshot concurrency proof)",
                    reviewRaceGate.Arrivals == 2);
                Check("SQLite-serialized review smoke check preserves one result without overwrite",
                    raceResults.Count(result => result == DesignReviewOutcome.Success) == 1 &&
                    (raceResults[0] is DesignReviewOutcome.Success or DesignReviewOutcome.Conflict or DesignReviewOutcome.NotEligible) &&
                    (raceResults[1] is DesignReviewOutcome.Success or DesignReviewOutcome.Conflict or DesignReviewOutcome.NotEligible) &&
                    reviewWinner is not null && raceFile.ReviewedByUserId == reviewWinner &&
                    raceFile.ReviewedAt is not null &&
                    raceFile.ReviewStatus == (reviewWinner == "staff-test"
                        ? DesignReviewStatus.Approved : DesignReviewStatus.Rejected) &&
                    raceFile.RejectionReason == (reviewWinner == "staff-test" ? null : "Cần chỉnh sửa") &&
                    raceOrder.Status == (reviewWinner == "staff-test"
                        ? OrderStatus.PendingReview : OrderStatus.RevisionRequired) &&
                    raceHistory.Count == (reviewWinner == "staff-test" ? 1 : 2) &&
                    (reviewWinner == "staff-test" ||
                     raceHistory[^1].PreviousStatus == OrderStatus.PendingReview &&
                     raceHistory[^1].NewStatus == OrderStatus.RevisionRequired &&
                     raceHistory[^1].ChangedByUserId == reviewWinner));

                var crossRaceFixture = await CreateReviewFixtureAsync(true, "ICH-20261213-908");
                // Concurrent start only: the Review transition makes reupload eligible after commit.
                var reusedFilePath = runtimeStorage.ResolvePath(crossRaceFixture.Back!.StorageKey)!;
                await File.WriteAllBytesAsync(reusedFilePath, png);
                var reviewReuploadGate = new ConcurrentStartBarrier(expectedRequests: 2);
                await using var reviewRaceDb = new AppDbContext(freshOptions);
                await using var reuploadRaceDb = new AppDbContext(freshOptions);
                var reviewRaceService = new DesignRevisions(reviewRaceDb, runtimeStorage, TimeProvider.System);
                var reuploadRaceService = new DesignRevisions(reuploadRaceDb, runtimeStorage, TimeProvider.System);
                using var concurrentReuploadStream = new MemoryStream(png);
                var concurrentFrontUpload = new FormFile(concurrentReuploadStream, 0, png.Length,
                    "FrontFile", "concurrent-front.png")
                {
                    Headers = new HeaderDictionary(), ContentType = "image/png"
                };
                async Task<DesignReviewOutcome> StartReviewAgainstReuploadAsync()
                {
                    await reviewReuploadGate.ArriveAndWaitAsync();
                    return await reviewRaceService.ReviewFileAsync("admin-test", crossRaceFixture.Order.Id,
                        crossRaceFixture.Front.Id, false, "Cần thay đổi mặt trước", default);
                }
                async Task<DesignReuploadOutcome> StartCustomerReuploadAsync()
                {
                    await reviewReuploadGate.ArriveAndWaitAsync();
                    return await reuploadRaceService.ReuploadAsync("customer-a", crossRaceFixture.Order.Id,
                        [new DesignReuploadItem
                        {
                            OrderItemId = crossRaceFixture.Item.Id, FrontFile = concurrentFrontUpload
                        }], default);
                }
                var crossReviewTask = StartReviewAgainstReuploadAsync();
                var crossReuploadTask = StartCustomerReuploadAsync();
                await Task.WhenAll(crossReviewTask, crossReuploadTask);
                var crossReviewResult = await crossReviewTask;
                var crossReuploadResult = await crossReuploadTask;
                runtimeDb.ChangeTracker.Clear();
                var crossRaceOldRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == crossRaceFixture.Revision.Id);
                var crossRaceOldFront = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == crossRaceFixture.Front.Id);
                var crossRaceOldBack = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == crossRaceFixture.Back.Id);
                var crossRaceNewRevisions = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .Where(row => row.OrderItemId == crossRaceFixture.Item.Id)
                    .OrderBy(row => row.RevisionNumber).ToListAsync();
                var crossRaceOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == crossRaceFixture.Order.Id);
                var crossRaceHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .Where(row => row.OrderId == crossRaceFixture.Order.Id).OrderBy(row => row.Id).ToListAsync();
                var reuploadWonRace = crossReuploadResult == DesignReuploadOutcome.Success;
                Check("Review/reupload invocation start gate releases both calls (not a same-snapshot concurrency proof)",
                    reviewReuploadGate.Arrivals == 2);
                var crossRaceConsistent =
                    crossReviewResult == DesignReviewOutcome.Success &&
                    (crossReuploadResult is DesignReuploadOutcome.Success or DesignReuploadOutcome.Conflict or
                        DesignReuploadOutcome.NotEligible);
                if (crossRaceNewRevisions.Count == 2)
                {
                    var newRevisionFiles = await runtimeDb.DesignFiles.AsNoTracking()
                        .Where(file => file.OrderItemRevisionId == crossRaceNewRevisions[1].Id).ToListAsync();
                    var crossRaceNewBack = newRevisionFiles.Single(file => file.Side == PrintSide.Back);
                    crossRaceConsistent &= reuploadWonRace && crossRaceOrder.Status == OrderStatus.PendingReview &&
                        crossReuploadResult == DesignReuploadOutcome.Success &&
                        newRevisionFiles.Count == 2 &&
                        crossRaceOldFront.ReviewStatus == DesignReviewStatus.Rejected &&
                        crossRaceOldFront.ReviewedByUserId == "admin-test" &&
                        crossRaceOldRevision.ReviewStatus == DesignReviewStatus.Rejected &&
                        crossRaceOldRevision.ReviewedByUserId == "admin-test" &&
                        crossRaceOldBack.ReviewStatus == DesignReviewStatus.Pending &&
                        crossRaceOldBack.StorageKey == crossRaceNewBack.StorageKey &&
                        crossRaceHistory.Count == 3 &&
                        crossRaceHistory[^1].PreviousStatus == OrderStatus.RevisionRequired &&
                        crossRaceHistory[^1].NewStatus == OrderStatus.PendingReview &&
                        newRevisionFiles.All(file => file.ReviewStatus == DesignReviewStatus.Pending &&
                            file.ReviewedByUserId is null && file.ReviewedAt is null && file.RejectionReason is null);
                }
                else
                {
                    crossRaceConsistent &= !reuploadWonRace && crossRaceNewRevisions.Count == 1 &&
                        crossRaceOrder.Status == OrderStatus.RevisionRequired &&
                        crossRaceOldRevision.ReviewStatus == DesignReviewStatus.Rejected &&
                        (crossReuploadResult is DesignReuploadOutcome.NotEligible or DesignReuploadOutcome.Conflict) &&
                        crossRaceOldBack.ReviewStatus == DesignReviewStatus.Pending &&
                        crossRaceOldFront.ReviewStatus == DesignReviewStatus.Rejected &&
                        crossRaceOldFront.ReviewedByUserId == "admin-test" &&
                        crossRaceHistory.Count == 2 &&
                        crossRaceHistory[^1].PreviousStatus == OrderStatus.PendingReview &&
                        crossRaceHistory[^1].NewStatus == OrderStatus.RevisionRequired;
                }
                Check("SQLite-serialized Review/reupload smoke check leaves revision and Order states consistent",
                    crossRaceConsistent);
                var committedRevisionHasIndependentReviewState = crossRaceNewRevisions.Count == 1;
                if (crossRaceNewRevisions.Count == 2)
                {
                    var latestRevisionFiles = await runtimeDb.DesignFiles.AsNoTracking()
                        .Where(file => file.OrderItemRevisionId == crossRaceNewRevisions[1].Id).ToListAsync();
                    committedRevisionHasIndependentReviewState =
                        crossRaceNewRevisions[1].ReviewStatus == DesignReviewStatus.Pending &&
                        latestRevisionFiles.All(file => file.ReviewStatus == DesignReviewStatus.Pending &&
                            file.ReviewedByUserId is null && file.ReviewedAt is null && file.RejectionReason is null);
                }
                Check("committed reupload revision does not inherit old review results",
                    committedRevisionHasIndependentReviewState);

                var staleReviewOutcome = await reupload.ReviewFileAsync("staff-test", reuploadOrderId,
                    reuploadOldBackFileId, true, null, default);
                Check("review request for pre-reupload revision is rejected as stale",
                    staleReviewOutcome == DesignReviewOutcome.NotLatestRevision);

                var rollbackReviewFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-907");
                var rollbackTokenBefore = rollbackReviewFixture.Order.ConcurrencyToken;
                await runtimeDb.Database.ExecuteSqlRawAsync("""
                    CREATE TRIGGER f23_review_test_abort BEFORE UPDATE ON DesignFiles
                    BEGIN SELECT RAISE(ABORT, 'forced F23 review failure'); END;
                    """);
                var reviewRollbackTriggered = false;
                try
                {
                    await reupload.ReviewFileAsync("staff-test", rollbackReviewFixture.Order.Id,
                        rollbackReviewFixture.Front.Id, true, null, default);
                }
                catch (DbUpdateException) { reviewRollbackTriggered = true; }
                finally
                {
                    await runtimeDb.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS f23_review_test_abort");
                }
                runtimeDb.ChangeTracker.Clear();
                var rollbackReviewFile = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == rollbackReviewFixture.Front.Id);
                var rollbackReviewRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == rollbackReviewFixture.Revision.Id);
                var rollbackReviewOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == rollbackReviewFixture.Order.Id);
                Check("review transaction rolls back file, revision and Order concurrency token together",
                    reviewRollbackTriggered && rollbackReviewFile.ReviewStatus == DesignReviewStatus.Pending &&
                    rollbackReviewRevision.ReviewStatus == DesignReviewStatus.Pending &&
                    rollbackReviewOrder.ConcurrencyToken == rollbackTokenBefore &&
                    rollbackReviewOrder.Status == OrderStatus.PendingReview);

                var rejectHistoryRollbackFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-910");
                var rejectRollbackTokenBefore = rejectHistoryRollbackFixture.Order.ConcurrencyToken;
                var rejectRollbackHistoryBefore = await runtimeDb.OrderStatusHistory.CountAsync(row =>
                    row.OrderId == rejectHistoryRollbackFixture.Order.Id);
                await runtimeDb.Database.ExecuteSqlRawAsync("""
                    CREATE TRIGGER f23_reject_history_test_abort BEFORE INSERT ON OrderStatusHistory
                    BEGIN SELECT RAISE(ABORT, 'forced rejection history failure'); END;
                    """);
                var rejectHistoryFailureTriggered = false;
                try
                {
                    await reupload.ReviewFileAsync("admin-test", rejectHistoryRollbackFixture.Order.Id,
                        rejectHistoryRollbackFixture.Front.Id, false, "Yêu cầu chỉnh sửa", default);
                }
                catch (DbUpdateException) { rejectHistoryFailureTriggered = true; }
                finally
                {
                    await runtimeDb.Database.ExecuteSqlRawAsync("DROP TRIGGER IF EXISTS f23_reject_history_test_abort");
                }
                runtimeDb.ChangeTracker.Clear();
                var rejectRollbackFile = await runtimeDb.DesignFiles.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectHistoryRollbackFixture.Front.Id);
                var rejectRollbackRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectHistoryRollbackFixture.Revision.Id);
                var rejectRollbackOrder = await runtimeDb.Orders.AsNoTracking()
                    .SingleAsync(row => row.Id == rejectHistoryRollbackFixture.Order.Id);
                Check("history insert failure rolls back rejection, revision aggregate, Order status and token",
                    rejectHistoryFailureTriggered && rejectRollbackFile.ReviewStatus == DesignReviewStatus.Pending &&
                    rejectRollbackFile.ReviewedByUserId is null && rejectRollbackFile.RejectionReason is null &&
                    rejectRollbackRevision.ReviewStatus == DesignReviewStatus.Pending &&
                    rejectRollbackOrder.Status == OrderStatus.PendingReview &&
                    rejectRollbackOrder.ConcurrencyToken == rejectRollbackTokenBefore &&
                    await runtimeDb.OrderStatusHistory.CountAsync(row =>
                        row.OrderId == rejectHistoryRollbackFixture.Order.Id) == rejectRollbackHistoryBefore);

                var reviewUiAddress = app.Services.GetRequiredService<IServer>().Features
                    .Get<IServerAddressesFeature>()!.Addresses.Single();
                HttpClient ReviewRoleClient(string userId, string role) => new(
                    new HttpClientHandler { AllowAutoRedirect = false })
                {
                    BaseAddress = new Uri(reviewUiAddress),
                    DefaultRequestHeaders = { { "X-Test-User", userId }, { "X-Test-Role", role } }
                };
                async Task<(HttpResponseMessage Response, string Html, string Token)> GetReviewPageAsync(
                    HttpClient browser, int orderId, string path = "Staff/Orders/Details")
                {
                    var response = await browser.GetAsync($"/{path}/{orderId}");
                    var html = await response.Content.ReadAsStringAsync();
                    var token = Regex.Match(html,
                        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
                    return (response, html, token);
                }
                async Task CaptureF23Async(string name, int orderId, string role = "Staff", string user = "staff-test",
                    int width = 1440, int height = 1450)
                {
                    var directory = Environment.GetEnvironmentVariable("ICHIGO_F23_SCREENSHOT_DIR");
                    if (string.IsNullOrWhiteSpace(directory)) return;
                    Directory.CreateDirectory(directory);
                    var pageUrl = $"{reviewUiAddress}/Staff/Orders/Details/{orderId}?test-user={user}&test-role={role}";
                    await CaptureF22ScreenshotAsync(pageUrl, Path.Combine(directory, name), width, height);
                }

                var approveUiFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-911");
                try { _ = await new StaffOrderQueries(runtimeDb).GetDetailsAsync(approveUiFixture.Order.Id, default); }
                catch (Exception ex) { Console.WriteLine($"F23 query diagnostic: {ex}"); }
                using (var staffReviewClient = ReviewRoleClient("staff-test", "Staff"))
                {
                    var pendingPage = await GetReviewPageAsync(staffReviewClient, approveUiFixture.Order.Id);
                    if (pendingPage.Response.StatusCode != HttpStatusCode.OK)
                        Console.WriteLine(pendingPage.Html[..Math.Min(4000, pendingPage.Html.Length)]);
                    Check("Staff opens pending design review page with review controls and protected file link",
                        pendingPage.Response.StatusCode == HttpStatusCode.OK && pendingPage.Token.Length > 30 &&
                        pendingPage.Html.Contains("Approve", StringComparison.Ordinal) &&
                        pendingPage.Html.Contains("Reject", StringComparison.Ordinal) &&
                        pendingPage.Html.Contains($"/DesignFiles/Download/{approveUiFixture.Front.Id}", StringComparison.Ordinal) &&
                        !pendingPage.Html.Contains(approveUiFixture.Front.StorageKey, StringComparison.Ordinal) &&
                        !pendingPage.Html.Contains(approveUiFixture.Front.ContentHash, StringComparison.Ordinal));
                    await CaptureF23Async("f23-order-design-pending.png", approveUiFixture.Order.Id);
                    await CaptureF23Async("f23-reject-design.png", approveUiFixture.Order.Id);
                    await CaptureF23Async("f23-order-design-pending-mobile.png", approveUiFixture.Order.Id,
                        width: 390, height: 2200);

                    using var noCsrfReview = await staffReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{approveUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = approveUiFixture.Front.Id.ToString(), ["approve"] = "true"
                        }));
                    Check("Staff design review POST rejects missing antiforgery token",
                        noCsrfReview.StatusCode == HttpStatusCode.BadRequest);

                    using var approveResponse = await staffReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{approveUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = approveUiFixture.Front.Id.ToString(), ["approve"] = "true",
                            ["__RequestVerificationToken"] = pendingPage.Token
                        }));
                    runtimeDb.ChangeTracker.Clear();
                    var approvedUiFile = await runtimeDb.DesignFiles.AsNoTracking()
                        .SingleAsync(file => file.Id == approveUiFixture.Front.Id);
                    var approvedUiOrder = await runtimeDb.Orders.AsNoTracking()
                        .SingleAsync(order => order.Id == approveUiFixture.Order.Id);
                    Check("Staff POST approves pending design and keeps Order PendingReview",
                        approveResponse.StatusCode == HttpStatusCode.Redirect &&
                        approvedUiFile.ReviewStatus == DesignReviewStatus.Approved &&
                        approvedUiFile.ReviewedByUserId == "staff-test" &&
                        approvedUiOrder.Status == OrderStatus.PendingReview);
                    await CaptureF23Async("f23-approve-design.png", approveUiFixture.Order.Id);

                    using var repeatedReview = await staffReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{approveUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = approveUiFixture.Front.Id.ToString(), ["approve"] = "true",
                            ["__RequestVerificationToken"] = pendingPage.Token
                        }));
                    runtimeDb.ChangeTracker.Clear();
                    var stillApprovedFile = await runtimeDb.DesignFiles.AsNoTracking()
                        .SingleAsync(file => file.Id == approveUiFixture.Front.Id);
                    Check("already reviewed file cannot be reviewed again", repeatedReview.StatusCode == HttpStatusCode.Redirect &&
                        stillApprovedFile.ReviewStatus == DesignReviewStatus.Approved &&
                        stillApprovedFile.ReviewedByUserId == "staff-test");

                    using var staleRevisionReview = await staffReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{reuploadOrderId}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = reuploadOldBackFileId.ToString(), ["approve"] = "true",
                            ["__RequestVerificationToken"] = pendingPage.Token
                        }));
                    Check("old revision file cannot be reviewed through Staff endpoint",
                        staleRevisionReview.StatusCode == HttpStatusCode.Redirect &&
                        (await runtimeDb.DesignFiles.AsNoTracking().SingleAsync(file => file.Id == reuploadOldBackFileId))
                            .ReviewStatus == DesignReviewStatus.Approved);
                }

                var rejectUiFixture = await CreateReviewFixtureAsync(true, "ICH-20261213-912");
                using (var staffRejectClient = ReviewRoleClient("staff-test", "Staff"))
                {
                    var rejectPage = await GetReviewPageAsync(staffRejectClient, rejectUiFixture.Order.Id);
                    Check("Reject form requires a reason before submission",
                        rejectPage.Html.Contains("name=\"rejectionReason\"", StringComparison.Ordinal) &&
                        rejectPage.Html.Contains("required", StringComparison.Ordinal));
                    using var blankReasonResponse = await staffRejectClient.PostAsync(
                        $"/Staff/Orders/Review/{rejectUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = rejectUiFixture.Front.Id.ToString(), ["approve"] = "false",
                            ["rejectionReason"] = "  ", ["__RequestVerificationToken"] = rejectPage.Token
                        }));
                    var blankReasonOrder = await runtimeDb.Orders.AsNoTracking()
                        .SingleAsync(order => order.Id == rejectUiFixture.Order.Id);
                    var blankReasonFile = await runtimeDb.DesignFiles.AsNoTracking()
                        .SingleAsync(file => file.Id == rejectUiFixture.Front.Id);
                    Check("Staff Reject without reason does not change the design or Order",
                        blankReasonResponse.StatusCode == HttpStatusCode.Redirect &&
                        blankReasonOrder.Status == OrderStatus.PendingReview &&
                        blankReasonFile.ReviewStatus == DesignReviewStatus.Pending);

                    var freshRejectPage = await GetReviewPageAsync(staffRejectClient, rejectUiFixture.Order.Id);
                    using var rejectResponse = await staffRejectClient.PostAsync(
                        $"/Staff/Orders/Review/{rejectUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = rejectUiFixture.Front.Id.ToString(), ["approve"] = "false",
                            ["rejectionReason"] = "Màu in chưa đúng", ["__RequestVerificationToken"] = freshRejectPage.Token
                        }));
                    runtimeDb.ChangeTracker.Clear();
                    var rejectedUiFile = await runtimeDb.DesignFiles.AsNoTracking()
                        .SingleAsync(file => file.Id == rejectUiFixture.Front.Id);
                    var rejectedUiOrder = await runtimeDb.Orders.AsNoTracking()
                        .SingleAsync(order => order.Id == rejectUiFixture.Order.Id);
                    var rejectedUiHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                        .Where(row => row.OrderId == rejectUiFixture.Order.Id).OrderBy(row => row.Id).ToListAsync();
                    Check("Staff Reject writes reason and changes Order to RevisionRequired",
                        rejectResponse.StatusCode == HttpStatusCode.Redirect &&
                        rejectedUiFile.ReviewStatus == DesignReviewStatus.Rejected &&
                        rejectedUiFile.RejectionReason == "Màu in chưa đúng" &&
                        rejectedUiOrder.Status == OrderStatus.RevisionRequired &&
                        rejectedUiHistory.Last().PreviousStatus == OrderStatus.PendingReview &&
                        rejectedUiHistory.Last().NewStatus == OrderStatus.RevisionRequired &&
                        rejectedUiHistory.Last().ChangedByUserId == "staff-test");
                    await CaptureF23Async("f23-revision-required.png", rejectUiFixture.Order.Id);

                    using var customerReviewClient = ReviewRoleClient("customer-a", "Customer");
                    using var customerPage = await customerReviewClient.GetAsync($"/Customer/Orders/Details/{rejectUiFixture.Order.Id}");
                    var customerHtml = await customerPage.Content.ReadAsStringAsync();
                    var customerCsrf = Regex.Match(customerHtml,
                        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
                    using var forbiddenCustomerReview = await customerReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{rejectUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = rejectUiFixture.Back!.Id.ToString(), ["approve"] = "true",
                            ["__RequestVerificationToken"] = customerCsrf
                        }));
                    Check("Customer cannot POST the design review endpoint",
                        forbiddenCustomerReview.StatusCode == HttpStatusCode.Forbidden);
                    Check("Customer sees reupload form after Staff rejection",
                        customerPage.StatusCode == HttpStatusCode.OK && customerCsrf.Length > 30 &&
                        customerHtml.Contains("Gửi lại thiết kế", StringComparison.Ordinal));

                    using var multipart = new MultipartFormDataContent();
                    multipart.Add(new StringContent(rejectUiFixture.Item.Id.ToString()), "items[0].OrderItemId");
                    multipart.Add(new StringContent(customerCsrf), "__RequestVerificationToken");
                    var reuploadContent = new ByteArrayContent(png);
                    reuploadContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
                    multipart.Add(reuploadContent, "items[0].FrontFile", "customer-reupload.png");
                    using var customerReuploadResponse = await customerReviewClient.PostAsync(
                        $"/Customer/Orders/ReuploadDesign/{rejectUiFixture.Order.Id}", multipart);
                    runtimeDb.ChangeTracker.Clear();
                    var uiReuploadOrder = await runtimeDb.Orders.AsNoTracking()
                        .SingleAsync(order => order.Id == rejectUiFixture.Order.Id);
                    var uiLatestRevision = await runtimeDb.OrderItemRevisions.AsNoTracking()
                        .Where(revision => revision.OrderItemId == rejectUiFixture.Item.Id)
                        .OrderByDescending(revision => revision.RevisionNumber).FirstAsync();
                    Check("Customer can reupload after Staff Reject and Order returns to PendingReview",
                        customerReuploadResponse.StatusCode == HttpStatusCode.Redirect &&
                        uiReuploadOrder.Status == OrderStatus.PendingReview && uiLatestRevision.RevisionNumber == 2);

                    var customerAfterReupload = await GetReviewPageAsync(customerReviewClient,
                        rejectUiFixture.Order.Id, "Customer/Orders/Details");
                    Check("Customer sees successful reupload feedback", customerAfterReupload.Response.StatusCode == HttpStatusCode.OK &&
                        WebUtility.HtmlDecode(customerAfterReupload.Html)
                            .Contains("đã gửi phiên bản thiết kế mới", StringComparison.OrdinalIgnoreCase));
                    var f23EvidenceDirectory = Environment.GetEnvironmentVariable("ICHIGO_F23_SCREENSHOT_DIR");
                    if (!string.IsNullOrWhiteSpace(f23EvidenceDirectory))
                    {
                        Directory.CreateDirectory(f23EvidenceDirectory);
                        await CaptureF22ScreenshotAsync(
                            $"{reviewUiAddress}/Customer/Orders/Details/{rejectUiFixture.Order.Id}?test-user=customer-a&test-role=Customer",
                            Path.Combine(f23EvidenceDirectory, "f23-customer-reupload.png"), 1440, 1450);
                    }
                    using var staffLatestPage = await staffRejectClient.GetAsync($"/Staff/Orders/Details/{rejectUiFixture.Order.Id}");
                    var staffLatestHtml = await staffLatestPage.Content.ReadAsStringAsync();
                    Check("Staff sees new revision pending review after Customer reupload",
                        staffLatestPage.StatusCode == HttpStatusCode.OK && staffLatestHtml.Contains("Revision 2", StringComparison.Ordinal) &&
                        staffLatestHtml.Contains("Approve", StringComparison.Ordinal));
                    await CaptureF23Async("f23-new-revision-pending.png", rejectUiFixture.Order.Id);
                    using var staffNewRevisionReview = await staffRejectClient.PostAsync(
                        $"/Staff/Orders/Review/{rejectUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = (await runtimeDb.DesignFiles.AsNoTracking()
                                .Where(file => file.OrderItemRevisionId == uiLatestRevision.Id && file.Side == PrintSide.Front)
                                .Select(file => file.Id).SingleAsync()).ToString(),
                            ["approve"] = "true",
                            ["__RequestVerificationToken"] = Regex.Match(staffLatestHtml,
                                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value
                        }));
                    Check("Staff can review the new Customer revision", staffNewRevisionReview.StatusCode == HttpStatusCode.Redirect &&
                        (await runtimeDb.DesignFiles.AsNoTracking().SingleAsync(file =>
                            file.OrderItemRevisionId == uiLatestRevision.Id && file.Side == PrintSide.Front))
                            .ReviewStatus == DesignReviewStatus.Approved &&
                        (await runtimeDb.OrderItemRevisions.AsNoTracking().SingleAsync(row => row.Id == uiLatestRevision.Id))
                            .ReviewStatus == DesignReviewStatus.Pending);
                }

                var adminUiFixture = await CreateReviewFixtureAsync(false, "ICH-20261213-913");
                using (var adminReviewClient = ReviewRoleClient("admin-test", "Admin"))
                {
                    var adminPage = await GetReviewPageAsync(adminReviewClient, adminUiFixture.Order.Id);
                    using var adminApproveResponse = await adminReviewClient.PostAsync(
                        $"/Staff/Orders/Review/{adminUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["designFileId"] = adminUiFixture.Front.Id.ToString(), ["approve"] = "true",
                            ["__RequestVerificationToken"] = adminPage.Token
                        }));
                    Check("Admin can review a pending design file",
                        adminApproveResponse.StatusCode == HttpStatusCode.Redirect &&
                        (await runtimeDb.DesignFiles.AsNoTracking().SingleAsync(file => file.Id == adminUiFixture.Front.Id))
                            .ReviewedByUserId == "admin-test");
                }

                using (var guestReviewClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                       { BaseAddress = new Uri(reviewUiAddress) })
                using (var guestReviewPost = await guestReviewClient.PostAsync(
                           $"/Staff/Orders/Review/{approveUiFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["designFileId"] = approveUiFixture.Front.Id.ToString(), ["approve"] = "true"
                           })))
                    Check("Guest cannot POST the design review endpoint",
                        guestReviewPost.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest);

                var progressNow = DateTime.UtcNow;
                var progressOrder = new Order
                {
                    OrderCode = "ICH-20261214-F28", UserId = "customer-a", CheckoutToken = Guid.NewGuid().ToString("N"),
                    RecipientName = "Progress Customer", PhoneNumber = "0900000000", Email = "a@example.test",
                    ProvinceOrCity = "TP. Hồ Chí Minh", Ward = "Phường 1", AddressLine = "100 Test Street",
                    Status = OrderStatus.Batched, CreatedAt = progressNow
                };
                runtimeDb.Orders.Add(progressOrder);
                await runtimeDb.SaveChangesAsync();
                var progressItem = new OrderItem { OrderId = progressOrder.Id, ProductId = product.Id, CreatedAt = progressNow };
                runtimeDb.OrderItems.Add(progressItem);
                await runtimeDb.SaveChangesAsync();
                var progressRevision = new OrderItemRevision
                {
                    OrderItemId = progressItem.Id, ProductId = product.Id, ProductOptionId = option.Id,
                    RevisionNumber = 1, ProductNameSnapshot = product.Name, SizeSnapshot = option.Size,
                    MaterialSnapshot = option.Material, PrintSidesSnapshot = 1, ReferenceUnitPriceSnapshot = 120_000,
                    Quantity = 1, ReviewStatus = DesignReviewStatus.Approved, ReviewedByUserId = "staff-test",
                    ReviewedAt = progressNow, CreatedByUserId = "customer-a", CreatedAt = progressNow
                };
                runtimeDb.OrderItemRevisions.Add(progressRevision);
                await runtimeDb.SaveChangesAsync();
                runtimeDb.DesignFiles.Add(new DesignFile
                {
                    OrderItemRevisionId = progressRevision.Id, Side = PrintSide.Front, VersionNumber = 1,
                    OriginalFileName = "progress-approved.png", StorageKey = "private/progress-approved.png",
                    ContentType = "image/png", FileSize = 64, ContentHash = "progress-approved-hash",
                    ReviewStatus = DesignReviewStatus.Approved, UploadedByUserId = "customer-a",
                    ReviewedByUserId = "staff-test", UploadedAt = progressNow, ReviewedAt = progressNow, CreatedAt = progressNow
                });
                var acceptedQuote = new Quote
                {
                    OrderId = progressOrder.Id, VersionNumber = 1, Status = QuoteStatus.Accepted,
                    Subtotal = 120_000, DiscountAmount = 0, ShippingRegionCodeSnapshot = "LOCAL_TEST",
                    ShippingFeeAmount = 20_000, TotalAmount = 140_000, CreatedByUserId = "staff-test",
                    CreatedAt = progressNow, SentAt = progressNow, AcceptedAt = progressNow
                };
                runtimeDb.Quotes.Add(acceptedQuote);
                await runtimeDb.SaveChangesAsync();
                runtimeDb.QuoteItems.Add(new QuoteItem
                {
                    QuoteId = acceptedQuote.Id, OrderId = progressOrder.Id, OrderItemId = progressItem.Id,
                    OrderItemRevisionId = progressRevision.Id, UnitPrice = 120_000, LineTotal = 120_000
                });
                var closedBatch = new PreOrderBatch
                {
                    BatchCode = "F28-CLOSED-TEST", Name = "F28 test closed batch", OpenAt = progressNow.AddDays(-2),
                    CloseAt = progressNow.AddDays(-1), Status = BatchStatus.Closed, CreatedByUserId = "staff-test",
                    ClosedByUserId = "staff-test", CreatedAt = progressNow.AddDays(-2), ClosedAt = progressNow.AddDays(-1)
                };
                runtimeDb.PreOrderBatches.Add(closedBatch);
                runtimeDb.Payments.Add(new Payment
                {
                    QuoteId = acceptedQuote.Id, PaymentCode = "F28-TEST-PAYMENT", Provider = "Test",
                    IdempotencyKey = "F28-TEST-IDEMPOTENCY", Amount = 140_000, ReceivedAmount = 140_000,
                    Currency = "VND", ReceivedCurrency = "VND", Status = PaymentStatus.Succeeded,
                    ReconciliationStatus = ReconciliationStatus.None, CreatedAt = progressNow,
                    PaidAt = progressNow, VerifiedAt = progressNow
                });
                await runtimeDb.SaveChangesAsync();
                runtimeDb.PreOrderBatchItems.Add(new PreOrderBatchItem
                {
                    PreOrderBatchId = closedBatch.Id, OrderId = progressOrder.Id, QuoteId = acceptedQuote.Id,
                    AddedAt = progressNow.AddDays(-2), AddedByUserId = "staff-test"
                });
                await runtimeDb.SaveChangesAsync();

                using var staffProgressClient = ReviewRoleClient("staff-test", "Staff");
                using var adminProgressClient = ReviewRoleClient("admin-test", "Admin");
                using var customerProgressClient = ReviewRoleClient("customer-a", "Customer");
                using var guestProgressClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                    { BaseAddress = new Uri(reviewUiAddress) };
                async Task<(HttpResponseMessage Response, string Html, string Token)> GetProgressPageAsync(HttpClient http)
                {
                    var response = await http.GetAsync($"/Staff/Orders/Details/{progressOrder.Id}");
                    var html = await response.Content.ReadAsStringAsync();
                    return (response, html, Regex.Match(html,
                        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);
                }
                var staffProgressPage = await GetProgressPageAsync(staffProgressClient);
                var decodedProgressPage = WebUtility.HtmlDecode(staffProgressPage.Html);
                Check("Staff sees current Batched status and only eligible InProduction transition",
                    staffProgressPage.Response.StatusCode == HttpStatusCode.OK &&
                    decodedProgressPage.Contains("Đã xếp lô", StringComparison.Ordinal) &&
                    decodedProgressPage.Contains("name=\"newStatus\"", StringComparison.Ordinal) &&
                    decodedProgressPage.Contains("Đang sản xuất", StringComparison.Ordinal));
                var f28EvidenceDirectory = Environment.GetEnvironmentVariable("ICHIGO_F28_SCREENSHOT_DIR");
                if (!string.IsNullOrWhiteSpace(f28EvidenceDirectory))
                {
                    Directory.CreateDirectory(f28EvidenceDirectory);
                    var progressUrl = $"{reviewUiAddress}/Staff/Orders/Details/{progressOrder.Id}?test-user=staff-test&test-role=Staff";
                    await CaptureF22ScreenshotAsync(progressUrl, Path.Combine(f28EvidenceDirectory, "f28-current-status.png"), 1440, 1500);
                    await CaptureF22ScreenshotAsync(progressUrl, Path.Combine(f28EvidenceDirectory, "f28-update-progress.png"), 1440, 1500);
                    await CaptureF22ScreenshotAsync(progressUrl, Path.Combine(f28EvidenceDirectory, "f28-mobile.png"), 390, 2200);
                    Check("F28 current, update form and responsive screenshots captured from running test app",
                        new FileInfo(Path.Combine(f28EvidenceDirectory, "f28-current-status.png")).Length > 0 &&
                        new FileInfo(Path.Combine(f28EvidenceDirectory, "f28-update-progress.png")).Length > 0 &&
                        new FileInfo(Path.Combine(f28EvidenceDirectory, "f28-mobile.png")).Length > 0);
                }
                using (var missingCsrf = await staffProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string> { ["newStatus"] = "InProduction" })))
                    Check("F28 progress POST rejects missing antiforgery token", missingCsrf.StatusCode == HttpStatusCode.BadRequest);

                var historyBeforeInvalid = await runtimeDb.OrderStatusHistory.CountAsync(row => row.OrderId == progressOrder.Id);
                using (var skippedTransition = await staffProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "Shipping", ["__RequestVerificationToken"] = staffProgressPage.Token
                           })))
                    Check("F28 rejects skipped transition and writes no history",
                        skippedTransition.StatusCode == HttpStatusCode.Redirect &&
                        await runtimeDb.OrderStatusHistory.CountAsync(row => row.OrderId == progressOrder.Id) == historyBeforeInvalid &&
                        (await runtimeDb.Orders.AsNoTracking().SingleAsync(row => row.Id == progressOrder.Id)).Status == OrderStatus.Batched);

                var customerProgressPage = await GetProgressPageAsync(customerProgressClient);
                using (var customerUpdate = await customerProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "InProduction", ["__RequestVerificationToken"] = customerProgressPage.Token
                           })))
                    Check("Customer cannot update internal order progress", customerUpdate.StatusCode == HttpStatusCode.Forbidden);
                using (var guestUpdate = await guestProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string> { ["newStatus"] = "InProduction" })))
                    Check("Guest cannot update internal order progress",
                        guestUpdate.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest);

                await runtimeDb.Database.ExecuteSqlRawAsync("CREATE TRIGGER f28_history_test_abort BEFORE INSERT ON OrderStatusHistory BEGIN SELECT RAISE(ABORT, 'F28 history failure'); END");
                using (var historyFailure = await staffProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "InProduction", ["__RequestVerificationToken"] = staffProgressPage.Token
                           })))
                {
                    runtimeDb.ChangeTracker.Clear();
                    Check("F28 history persistence failure rolls back Order status",
                        historyFailure.StatusCode == HttpStatusCode.InternalServerError &&
                        (await runtimeDb.Orders.AsNoTracking().SingleAsync(row => row.Id == progressOrder.Id)).Status == OrderStatus.Batched &&
                        !await runtimeDb.OrderStatusHistory.AsNoTracking().AnyAsync(row => row.OrderId == progressOrder.Id));
                }
                await runtimeDb.Database.ExecuteSqlRawAsync("DROP TRIGGER f28_history_test_abort");

                using (var staffUpdate = await staffProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "InProduction", ["note"] = "Đã chuyển lệnh sang xưởng.",
                               ["__RequestVerificationToken"] = staffProgressPage.Token
                           })))
                    Check("Staff moves eligible order into production", staffUpdate.StatusCode == HttpStatusCode.Redirect);
                var afterProduction = await runtimeDb.Orders.AsNoTracking().SingleAsync(row => row.Id == progressOrder.Id);
                var productionHistory = await runtimeDb.OrderStatusHistory.AsNoTracking()
                    .SingleAsync(row => row.OrderId == progressOrder.Id && row.NewStatus == OrderStatus.InProduction);
                Check("F28 history records old/new status, actor and timestamp with concurrency token update",
                    afterProduction.Status == OrderStatus.InProduction && afterProduction.ConcurrencyToken != progressOrder.ConcurrencyToken &&
                    productionHistory.PreviousStatus == OrderStatus.Batched && productionHistory.ChangedByUserId == "staff-test" &&
                    productionHistory.ChangedAt > DateTime.UnixEpoch);
                if (!string.IsNullOrWhiteSpace(f28EvidenceDirectory))
                    await CaptureF22ScreenshotAsync($"{reviewUiAddress}/Staff/Orders/Details/{progressOrder.Id}?test-user=staff-test&test-role=Staff",
                        Path.Combine(f28EvidenceDirectory, "f28-updated-status.png"), 1440, 1500);

                // Korea leg (BR10): InProduction -> InTransitToVietnam -> ArrivedAtWarehouse before delivery.
                foreach (var koreaLeg in new[] { "InTransitToVietnam", "ArrivedAtWarehouse" })
                {
                    var legPage = await GetProgressPageAsync(adminProgressClient);
                    using var legUpdate = await adminProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                        new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["newStatus"] = koreaLeg, ["__RequestVerificationToken"] = legPage.Token
                        }));
                    Check($"Admin moves order to {koreaLeg}", legUpdate.StatusCode == HttpStatusCode.Redirect);
                }

                var adminProgressPage = await GetProgressPageAsync(adminProgressClient);
                using (var adminUpdate = await adminProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "Shipping", ["trackingNumber"] = "TEST-TRACK-001",
                               ["estimatedDeliveryAt"] = progressNow.AddDays(3).ToString("yyyy-MM-dd"),
                               ["__RequestVerificationToken"] = adminProgressPage.Token
                           })))
                    Check("Admin moves order to Shipping with delivery information", adminUpdate.StatusCode == HttpStatusCode.Redirect);
                var shippingOrder = await runtimeDb.Orders.AsNoTracking().SingleAsync(row => row.Id == progressOrder.Id);
                Check("Customer-facing delivery fields are saved", shippingOrder.Status == OrderStatus.Shipping &&
                    shippingOrder.TrackingNumber == "TEST-TRACK-001" && shippingOrder.EstimatedDeliveryAt != null);
                var completedPage = await GetProgressPageAsync(adminProgressClient);
                using (var completeUpdate = await adminProgressClient.PostAsync($"/Staff/Orders/UpdateProgress/{progressOrder.Id}",
                           new FormUrlEncodedContent(new Dictionary<string, string>
                           {
                               ["newStatus"] = "Completed", ["__RequestVerificationToken"] = completedPage.Token
                           })))
                    Check("Admin completes order through the next valid transition", completeUpdate.StatusCode == HttpStatusCode.Redirect);
                runtimeDb.ChangeTracker.Clear();
                var finalHistory = await runtimeDb.OrderStatusHistory.AsNoTracking().Where(row => row.OrderId == progressOrder.Id)
                    .OrderBy(row => row.Id).ToListAsync();
                Check("F28 writes one history record per successful status transition and none on failure",
                    finalHistory.Count == 5 && finalHistory[0].PreviousStatus == OrderStatus.Batched &&
                    finalHistory[0].NewStatus == OrderStatus.InProduction &&
                    finalHistory[1].NewStatus == OrderStatus.InTransitToVietnam &&
                    finalHistory[2].NewStatus == OrderStatus.ArrivedAtWarehouse &&
                    finalHistory[3].NewStatus == OrderStatus.Shipping &&
                    finalHistory[4].NewStatus == OrderStatus.Completed &&
                    (await runtimeDb.Orders.AsNoTracking().SingleAsync(row => row.Id == progressOrder.Id)).CompletedAt != null);
                if (!string.IsNullOrWhiteSpace(f28EvidenceDirectory))
                    await CaptureF22ScreenshotAsync($"{reviewUiAddress}/Staff/Orders/Details/{progressOrder.Id}?test-user=staff-test&test-role=Staff",
                        Path.Combine(f28EvidenceDirectory, "f28-order-history.png"), 1440, 1700);
            }
            var address = app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses.Single();
            var screenshotDirectory = Environment.GetEnvironmentVariable("ICHIGO_F22_SCREENSHOT_DIR");
            if (!string.IsNullOrWhiteSpace(screenshotDirectory))
            {
                Directory.CreateDirectory(screenshotDirectory);
                var staffPreview = "?test-user=staff-test&test-role=Staff";
                await CaptureF22ScreenshotAsync(address + "/Staff/Orders" + staffPreview,
                    Path.Combine(screenshotDirectory, "f22-orders-desktop.png"), 1440, 1100);
                await CaptureF22ScreenshotAsync(address + $"/Staff/Orders/Details/{nonGhnFixture.Order.Id}" + staffPreview,
                    Path.Combine(screenshotDirectory, "f22-order-details-desktop.png"), 1440, 1300);
                await CaptureF22ScreenshotAsync(address + $"/Staff/Orders/Details/{nonGhnFixture.Order.Id}" + staffPreview,
                    Path.Combine(screenshotDirectory, "f22-order-details-mobile.png"), 390, 1200);
                Check("F22 desktop list screenshot captured from isolated running app",
                    new FileInfo(Path.Combine(screenshotDirectory, "f22-orders-desktop.png")).Length > 0);
                Check("F22 desktop and mobile details screenshots captured from isolated running app",
                    new FileInfo(Path.Combine(screenshotDirectory, "f22-order-details-desktop.png")).Length > 0 &&
                    new FileInfo(Path.Combine(screenshotDirectory, "f22-order-details-mobile.png")).Length > 0);
            }
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                { BaseAddress = new Uri(address) };
            using var guestQuoteResponse = await client.GetAsync("/Admin/Quotes");
            Check("guest quote management HTTP denied", guestQuoteResponse.StatusCode == HttpStatusCode.Unauthorized);
            using var customerQuoteRequest = new HttpRequestMessage(HttpMethod.Get, "/Admin/Quotes");
            customerQuoteRequest.Headers.Add("X-Test-User", "customer-a");
            customerQuoteRequest.Headers.Add("X-Test-Role", "Customer");
            using var customerQuoteResponse = await client.SendAsync(customerQuoteRequest);
            Check("customer quote management HTTP denied", customerQuoteResponse.StatusCode == HttpStatusCode.Forbidden);

            HttpClient QuoteRoleClient(string userId, string role)
            {
                var roleClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                    { BaseAddress = new Uri(address) };
                roleClient.DefaultRequestHeaders.Add("X-Test-User", userId);
                roleClient.DefaultRequestHeaders.Add("X-Test-Role", role);
                return roleClient;
            }
            using var adminQuoteClient = QuoteRoleClient("admin-test", "Admin");
            using var staffQuoteClient = QuoteRoleClient("staff-test", "Staff");
            using var adminOrderClient = QuoteRoleClient("admin-test", "Admin");
            using var staffOrderClient = QuoteRoleClient("staff-test", "Staff");
            using var customerOrderClient = QuoteRoleClient("customer-a", "Customer");
            using var otherCustomerOrderClient = QuoteRoleClient("customer-b", "Customer");
            using var oldRevisionReusedFileDownload = await staffOrderClient.GetAsync(
                $"/DesignFiles/Download/{reuploadOldBackFileId}");
            using var newRevisionReusedFileDownload = await staffOrderClient.GetAsync(
                $"/DesignFiles/Download/{reuploadNewBackFileId}");
            var oldRevisionBytes = await oldRevisionReusedFileDownload.Content.ReadAsByteArrayAsync();
            var newRevisionBytes = await newRevisionReusedFileDownload.Content.ReadAsByteArrayAsync();
            Check("reused physical design remains accessible through protected endpoint for old revision",
                oldRevisionReusedFileDownload.StatusCode == HttpStatusCode.OK && oldRevisionBytes.SequenceEqual(png));
            Check("reused physical design remains accessible through protected endpoint for new revision",
                newRevisionReusedFileDownload.StatusCode == HttpStatusCode.OK && newRevisionBytes.SequenceEqual(png));
            var f22Order = await freshDb.Orders.AsNoTracking().SingleAsync(row => row.Id == nonGhnFixture.Order.Id);
            var f22FileId = await freshDb.DesignFiles.AsNoTracking()
                .Where(file => file.OrderItemRevisionId == nonGhnFixture.Revision.Id)
                .Select(file => file.Id).SingleAsync();
            var f22HistoryCount = await freshDb.OrderStatusHistory.CountAsync(row => row.OrderId == f22Order.Id);
            var f22RevisionCount = await freshDb.OrderItemRevisions.CountAsync(row =>
                freshDb.OrderItems.Any(item => item.Id == row.OrderItemId && item.OrderId == f22Order.Id));
            var f22QuoteCount = await freshDb.Quotes.CountAsync(row => row.OrderId == f22Order.Id);
            using var guestOrderResponse = await client.GetAsync("/Staff/Orders");
            using var customerOrderResponse = await customerOrderClient.GetAsync("/Staff/Orders");
            using var staffOrderResponse = await staffOrderClient.GetAsync("/Staff/Orders");
            using var adminOrderResponse = await adminOrderClient.GetAsync("/Staff/Orders");
            Check("guest order lookup HTTP denied", guestOrderResponse.StatusCode == HttpStatusCode.Unauthorized);
            Check("customer order lookup HTTP denied", customerOrderResponse.StatusCode == HttpStatusCode.Forbidden);
            Check("staff order lookup HTTP allowed", staffOrderResponse.StatusCode == HttpStatusCode.OK);
            Check("admin order lookup HTTP allowed", adminOrderResponse.StatusCode == HttpStatusCode.OK);
            using var filteredOrderResponse = await staffOrderClient.GetAsync("/Staff/Orders?status=AwaitingQuoteConfirmation");
            var filteredOrderHtml = await filteredOrderResponse.Content.ReadAsStringAsync();
            Check("order status filter returns selected status orders", filteredOrderResponse.StatusCode == HttpStatusCode.OK &&
                filteredOrderHtml.Contains(nonGhnFixture.Order.OrderCode, StringComparison.Ordinal) &&
                !filteredOrderHtml.Contains(order.OrderCode, StringComparison.Ordinal));
            using var invalidOrderFilter = await staffOrderClient.GetAsync("/Staff/Orders?status=NotAStatus");
            Check("unknown order status filter rejected", invalidOrderFilter.StatusCode == HttpStatusCode.BadRequest);
            using var orderDetailsResponse = await staffOrderClient.GetAsync($"/Staff/Orders/Details/{f22Order.Id}");
            var orderDetailsHtml = await orderDetailsResponse.Content.ReadAsStringAsync();
            var protectedFileLink = $"/DesignFiles/Download/{f22FileId}";
            Check("staff views order details with product, revision, file link and history",
                orderDetailsResponse.StatusCode == HttpStatusCode.OK &&
                orderDetailsHtml.Contains(f22Order.OrderCode, StringComparison.Ordinal) &&
                orderDetailsHtml.Contains("Test Slogan", StringComparison.Ordinal) &&
                orderDetailsHtml.Contains("Revision", StringComparison.Ordinal) &&
                orderDetailsHtml.Contains("141,000", StringComparison.Ordinal) &&
                orderDetailsHtml.Contains(protectedFileLink, StringComparison.Ordinal) &&
                orderDetailsHtml.Contains("Lịch sử trạng thái", StringComparison.Ordinal));
            Check("design review controls are hidden when Order is outside PendingReview",
                !orderDetailsHtml.Contains("Approve", StringComparison.Ordinal) &&
                !orderDetailsHtml.Contains("Reject", StringComparison.Ordinal));
            using var missingOrderDetails = await staffOrderClient.GetAsync("/Staff/Orders/Details/2147483647");
            Check("missing order details returns not found", missingOrderDetails.StatusCode == HttpStatusCode.NotFound);
            using var protectedOrderFile = await otherCustomerOrderClient.GetAsync(protectedFileLink);
            Check("order design file continues to use protected download endpoint",
                protectedOrderFile.StatusCode == HttpStatusCode.NotFound);
            Check("order lookup leaves status, history and revisions unchanged",
                (await freshDb.Orders.AsNoTracking().SingleAsync(row => row.Id == f22Order.Id)).Status == f22Order.Status &&
                await freshDb.OrderStatusHistory.CountAsync(row => row.OrderId == f22Order.Id) == f22HistoryCount &&
                await freshDb.OrderItemRevisions.CountAsync(row =>
                    freshDb.OrderItems.Any(item => item.Id == row.OrderItemId && item.OrderId == f22Order.Id)) == f22RevisionCount &&
                await freshDb.Quotes.CountAsync(row => row.OrderId == f22Order.Id) == f22QuoteCount);
            using var adminQuoteResponse = await adminQuoteClient.GetAsync("/Admin/Quotes");
            using var staffQuoteResponse = await staffQuoteClient.GetAsync("/Admin/Quotes");
            Check("admin quote management HTTP allowed", adminQuoteResponse.StatusCode == HttpStatusCode.OK);
            Check("staff quote management HTTP allowed", staffQuoteResponse.StatusCode == HttpStatusCode.OK);
            using var invalidQuoteEdit = await adminQuoteClient.GetAsync("/Admin/Quotes/Edit/2147483647");
            Check("quote editor returns not found for missing order", invalidQuoteEdit.StatusCode == HttpStatusCode.NotFound);
            using var ineligibleQuoteEdit = await adminQuoteClient.GetAsync($"/Admin/Quotes/Edit/{ghnFixture.Order.Id}");
            Check("quote editor hides ineligible paid order", ineligibleQuoteEdit.StatusCode == HttpStatusCode.NotFound);

            using var quoteEdit = await staffQuoteClient.GetAsync($"/Admin/Quotes/Edit/{nonGhnFixture.Order.Id}");
            var quoteEditHtml = await quoteEdit.Content.ReadAsStringAsync();
            var quoteCsrf = Regex.Match(quoteEditHtml,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            var quoteCountBeforeInvalidPost = await freshDb.Quotes.CountAsync(quote => quote.OrderId == nonGhnFixture.Order.Id);
            using var quotePostWithoutCsrf = await staffQuoteClient.PostAsync(
                $"/Admin/Quotes/Save/{nonGhnFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Form.RecipientName"] = ""
                }));
            Check("quote Save POST without CSRF rejected", quotePostWithoutCsrf.StatusCode == HttpStatusCode.BadRequest);
            using var quotePostInvalid = await staffQuoteClient.PostAsync(
                $"/Admin/Quotes/Save/{nonGhnFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Form.RecipientName"] = "",
                    ["Form.PhoneNumber"] = "0900000000",
                    ["Form.ProvinceOrCity"] = "TP. Hồ Chí Minh",
                    ["Form.Ward"] = "Phường 1",
                    ["Form.AddressLine"] = "123 Main Road, Quận 1",
                    ["Form.Lines[0].OrderItemId"] = nonGhnFixture.Item.Id.ToString(),
                    ["Form.Lines[0].UnitPrice"] = "120000",
                    ["__RequestVerificationToken"] = quoteCsrf
                }));
            var quotePostInvalidBody = await quotePostInvalid.Content.ReadAsStringAsync();
            var invalidQuotePostPassed = quotePostInvalid.StatusCode == HttpStatusCode.OK &&
                (await freshDb.Quotes.CountAsync(quote => quote.OrderId == nonGhnFixture.Order.Id)) == quoteCountBeforeInvalidPost;
            if (!invalidQuotePostPassed)
                Console.WriteLine($"DETAIL quote Save invalid model: HTTP {(int)quotePostInvalid.StatusCode}; token length {quoteCsrf.Length}; response {quotePostInvalidBody[..Math.Min(300, quotePostInvalidBody.Length)]}");
            Check("quote Save invalid model returns validation page", invalidQuotePostPassed);
            using var quotePostMissingLines = await staffQuoteClient.PostAsync(
                $"/Admin/Quotes/Save/{nonGhnFixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Form.RecipientName"] = "",
                    ["Form.PhoneNumber"] = "0900000000",
                    ["Form.ProvinceOrCity"] = "TP. Hồ Chí Minh",
                    ["Form.Ward"] = "Phường 1",
                    ["Form.AddressLine"] = "123 Main Road, Quận 1",
                    ["__RequestVerificationToken"] = quoteCsrf
                }));
            Check("quote Save incomplete lines return validation page",
                quotePostMissingLines.StatusCode == HttpStatusCode.OK &&
                (await freshDb.Quotes.CountAsync(quote => quote.OrderId == nonGhnFixture.Order.Id)) == quoteCountBeforeInvalidPost);

            var f24Fixture = await AddApprovedOrderAsync("ICH-20261214-F24", "LOCAL_TEST", 31_000);
            var f24ScreenshotDirectory = Environment.GetEnvironmentVariable("ICHIGO_F24_SCREENSHOT_DIR");
            async Task CaptureF24Async(string fileName, string url, int height)
            {
                if (string.IsNullOrWhiteSpace(f24ScreenshotDirectory)) return;
                Directory.CreateDirectory(f24ScreenshotDirectory);
                await CaptureF22ScreenshotAsync(url, Path.Combine(f24ScreenshotDirectory, fileName), 1440, height);
            }

            var f24CreateUrl = $"{address}/Admin/Quotes/Edit/{f24Fixture.Order.Id}?test-user=staff-test&test-role=Staff";
            using var f24CreatePage = await staffQuoteClient.GetAsync($"/Admin/Quotes/Edit/{f24Fixture.Order.Id}");
            var f24CreateHtml = await f24CreatePage.Content.ReadAsStringAsync();
            var f24CreateCsrf = Regex.Match(f24CreateHtml,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Check("F24 Staff opens a valid new Quote editor",
                f24CreatePage.StatusCode == HttpStatusCode.OK && f24CreateCsrf.Length > 30 &&
                f24CreateHtml.Contains(f24Fixture.Order.OrderCode, StringComparison.Ordinal));
            await CaptureF24Async("f24-staff-create-quote.png", f24CreateUrl, 1700);
            using var f24CreateResponse = await staffQuoteClient.PostAsync(
                $"/Admin/Quotes/Save/{f24Fixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Form.RecipientName"] = "Quote Customer",
                    ["Form.PhoneNumber"] = "0900000000",
                    ["Form.ProvinceOrCity"] = "TP. Hồ Chí Minh",
                    ["Form.Ward"] = "Phường 1",
                    ["Form.AddressLine"] = "123 Main Road, Quận 1",
                    ["Form.Lines[0].OrderItemId"] = f24Fixture.Item.Id.ToString(),
                    ["Form.Lines[0].UnitPrice"] = "120000",
                    ["__RequestVerificationToken"] = f24CreateCsrf
                }));
            var f24QuoteOne = await freshDb.Quotes.AsNoTracking()
                .SingleAsync(quote => quote.OrderId == f24Fixture.Order.Id);
            Check("F24 Staff creates and sends the first Quote revision",
                f24CreateResponse.StatusCode == HttpStatusCode.Redirect &&
                f24QuoteOne.Status == QuoteStatus.Sent && f24QuoteOne.VersionNumber == 1);

            using var f24UpdatePage = await staffQuoteClient.GetAsync($"/Admin/Quotes/Edit/{f24Fixture.Order.Id}");
            var f24UpdateHtml = await f24UpdatePage.Content.ReadAsStringAsync();
            var f24UpdateCsrf = Regex.Match(f24UpdateHtml,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Check("F24 Staff can reopen the current Quote to prepare an update",
                f24UpdatePage.StatusCode == HttpStatusCode.OK && f24UpdateCsrf.Length > 30 &&
                f24UpdateHtml.Contains(f24QuoteOne.Id.ToString(), StringComparison.Ordinal));
            var f24UpdateUrl = $"{address}/Admin/Quotes/Edit/{f24Fixture.Order.Id}?test-user=staff-test&test-role=Staff";
            await CaptureF24Async("f24-staff-update-quote.png", f24UpdateUrl, 1700);
            using var f24UpdateResponse = await staffQuoteClient.PostAsync(
                $"/Admin/Quotes/Save/{f24Fixture.Order.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["Form.ExpectedQuoteId"] = f24QuoteOne.Id.ToString(),
                    ["Form.RecipientName"] = "Quote Customer",
                    ["Form.PhoneNumber"] = "0900000000",
                    ["Form.ProvinceOrCity"] = "TP. Hồ Chí Minh",
                    ["Form.Ward"] = "Phường 1",
                    ["Form.AddressLine"] = "123 Main Road, Quận 1",
                    ["Form.Lines[0].OrderItemId"] = f24Fixture.Item.Id.ToString(),
                    ["Form.Lines[0].UnitPrice"] = "130000",
                    ["Form.Note"] = "Phiên bản điều chỉnh",
                    ["__RequestVerificationToken"] = f24UpdateCsrf
                }));
            freshDb.ChangeTracker.Clear();
            var f24QuoteRows = await freshDb.Quotes.AsNoTracking().Where(quote =>
                    quote.OrderId == f24Fixture.Order.Id).OrderBy(quote => quote.VersionNumber).ToListAsync();
            Check("F24 Staff updates Quote by creating a new current revision",
                f24UpdateResponse.StatusCode == HttpStatusCode.Redirect && f24QuoteRows.Count == 2 &&
                f24QuoteRows[0].Status == QuoteStatus.Superseded && f24QuoteRows[0].TotalAmount == 151_000 &&
                f24QuoteRows[1].Status == QuoteStatus.Sent && f24QuoteRows[1].VersionNumber == 2 &&
                f24QuoteRows[1].TotalAmount == 161_000);

            var f24CurrentQuote = f24QuoteRows[1];
            var f24CustomerUrl =
                $"{address}/Customer/Orders/Details/{f24Fixture.Order.Id}?test-user=customer-a&test-role=Customer";
            using var f24CustomerPage = await customerOrderClient.GetAsync(
                $"/Customer/Orders/Details/{f24Fixture.Order.Id}");
            var f24CustomerHtml = await f24CustomerPage.Content.ReadAsStringAsync();
            var f24CustomerCsrf = Regex.Match(f24CustomerHtml,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Check("F24 Customer sees the latest Quote and Accept action",
                f24CustomerPage.StatusCode == HttpStatusCode.OK && f24CustomerCsrf.Length > 30 &&
                f24CustomerHtml.Contains("BÁO GIÁ · PHIÊN BẢN 2", StringComparison.Ordinal) &&
                f24CustomerHtml.Contains("Xác nhận báo giá", StringComparison.Ordinal) &&
                !f24CustomerHtml.Contains("V@quote", StringComparison.Ordinal));
            await CaptureF24Async("f24-customer-view-quote.png", f24CustomerUrl, 2200);
            await CaptureF24Async("f24-customer-accept-quote.png", f24CustomerUrl, 2200);
            using var f24AcceptResponse = await customerOrderClient.PostAsync(
                $"/Customer/Orders/AcceptQuote?quoteId={f24CurrentQuote.Id}",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["quoteId"] = f24CurrentQuote.Id.ToString(),
                    ["__RequestVerificationToken"] = f24CustomerCsrf
                }));
            freshDb.ChangeTracker.Clear();
            var f24AcceptedQuote = await freshDb.Quotes.AsNoTracking()
                .SingleAsync(quote => quote.Id == f24CurrentQuote.Id);
            var f24AcceptedOrder = await freshDb.Orders.AsNoTracking()
                .SingleAsync(order => order.Id == f24Fixture.Order.Id);
            var f24AcceptHistory = await freshDb.OrderStatusHistory.AsNoTracking()
                .SingleAsync(history => history.OrderId == f24Fixture.Order.Id &&
                    history.NewStatus == OrderStatus.AwaitingPayment);
            Check("F24 Customer accepts the current Quote and Order moves to AwaitingPayment",
                f24AcceptResponse.StatusCode == HttpStatusCode.Redirect &&
                f24AcceptedQuote.Status == QuoteStatus.Accepted &&
                f24AcceptedOrder.Status == OrderStatus.AwaitingPayment &&
                f24AcceptHistory.PreviousStatus == OrderStatus.AwaitingQuoteConfirmation &&
                f24AcceptHistory.ChangedByUserId == "customer-a");
            await CaptureF24Async("f24-order-after-accept.png", f24CustomerUrl, 2200);
            await CaptureF24Async("f24-customer-accepted.png", f24CustomerUrl, 2200);

            using var guest = await client.GetAsync("/Customer/Checkout");
            Check("guest checkout HTTP denied", guest.StatusCode == HttpStatusCode.Unauthorized);
            using var login = await client.GetAsync("/test-login/customer-a");
            using var cartResponse = await client.GetAsync("/Cart");
            var cartHtml = await cartResponse.Content.ReadAsStringAsync();
            Check("cart offers checkout and cross selling", cartResponse.StatusCode == HttpStatusCode.OK &&
                cartHtml.Contains("Tiếp tục gửi yêu cầu đặt in") && cartHtml.Contains("Test Uchiwa"));
            using var cartState = await client.GetAsync("/Cart/State");
            var stateText = await cartState.Content.ReadAsStringAsync();
            Check("AJAX cart state is customer scoped", cartState.StatusCode == HttpStatusCode.OK &&
                stateText.Contains("totalQuantity") && stateText.Contains("token"));
            var cartCsrf = Regex.Match(cartHtml,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            var cartLine = await freshDb.CartItems.SingleAsync(row => row.UserId == "customer-a");
            using var quantityRequest = new HttpRequestMessage(HttpMethod.Post, "/Cart/UpdateQuantity")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["CartItemId"] = cartLine.Id.ToString(), ["Quantity"] = "2",
                    ["ConcurrencyToken"] = cartLine.ConcurrencyToken,
                    ["__RequestVerificationToken"] = cartCsrf
                })
            };
            quantityRequest.Headers.Add("X-Requested-With", "XMLHttpRequest");
            using var quantityResponse = await client.SendAsync(quantityRequest);
            var quantityText = await quantityResponse.Content.ReadAsStringAsync();
            Check("AJAX quantity returns authoritative cart and fresh token",
                quantityResponse.StatusCode == HttpStatusCode.OK && quantityText.Contains("\"ok\":true") &&
                quantityText.Contains("lineTotal") && quantityText.Contains("subtotal") &&
                quantityText.Contains("totalQuantity") &&
                (await freshDb.CartItems.AsNoTracking().SingleAsync(row => row.Id == cartLine.Id)).Quantity == 2);
            using var checkoutResponse = await client.GetAsync("/Customer/Checkout");
            var html = await checkoutResponse.Content.ReadAsStringAsync();
            Check("checkout Razor shows shipping and BR01 notice", checkoutResponse.StatusCode == HttpStatusCode.OK &&
                html.Contains(args.Contains("--preview", StringComparer.Ordinal) ? "HCMC_PREVIEW" : "LOCAL_TEST") && html.Contains("Bạn chưa cần thanh toán") &&
                html.Contains("Test Slogan"));
            var token = Regex.Match(html, "name=\"CheckoutToken\" value=\"([^\"]+)\"").Groups[1].Value;
            var csrf = Regex.Match(html,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Check("checkout form has signed token and CSRF", token.Length > 30 && csrf.Length > 30);
            if (args.Contains("--preview", StringComparer.Ordinal))
            {
                async Task<string> Estimate(string province, string address)
                {
                    using var response = await client.PostAsync("/Customer/Checkout/EstimateShipping",
                        new FormUrlEncodedContent(new Dictionary<string, string>
                        {
                            ["province"] = province, ["ward"] = "Phường Bến Nghé",
                            ["address"] = address, ["__RequestVerificationToken"] = csrf
                        }));
                    return await response.Content.ReadAsStringAsync();
                }
                Check("preview Q1 with accents resolves first DB tariff",
                    (await Estimate("TP. Hồ Chí Minh", "Nguyễn Huệ, Quận 1")).Contains("\"fee\":88000"));
                Check("preview Q1 abbreviation resolves first DB tariff",
                    (await Estimate("TP. Hồ Chí Minh", "Nguyễn Huệ, Q1")).Contains("\"fee\":88000"));
                Check("preview unaccented address resolves first DB tariff",
                    (await Estimate("Ho Chi Minh", "Nguyen Hue, Quan 1")).Contains("\"fee\":88000"));
                Check("preview Q7 resolves second DB tariff",
                    (await Estimate("TP. Hồ Chí Minh", "Nguyễn Thị Thập, Quận 7")).Contains("\"fee\":30000"));
                Check("preview Bình Chánh resolves second DB tariff",
                    (await Estimate("TP. Hồ Chí Minh", "Quốc lộ 50, Bình Chánh")).Contains("\"fee\":30000"));
                Check("preview outside city has no fee",
                    (await Estimate("Hà Nội", "Quận 1")).Contains("\"status\":\"outside\""));
            }
            Dictionary<string, string> Fields() => new()
            {
                ["CheckoutToken"] = token, ["RecipientName"] = "HTTP Customer",
                ["PhoneNumber"] = "0900000000", ["Email"] = "a@example.test",
                ["ProvinceOrCity"] = "TP. Hồ Chí Minh",
                ["AddressLine"] = "1 Nguyễn Huệ, Q1",
                ["ShippingRegionCode"] = "LOCAL_TEST",
                ["RequestedVoucherCode"] = "demo10", ["UserId"] = "customer-b",
                ["ShippingFeeAmountSnapshot"] = "1", ["Status"] = "4"
            };
            using var noCsrf = await client.PostAsync("/Customer/Checkout/Submit", new FormUrlEncodedContent(Fields()));
            Check("checkout POST without CSRF blocked", noCsrf.StatusCode == HttpStatusCode.BadRequest);
            var badCsrfFields = Fields(); badCsrfFields["__RequestVerificationToken"] = "tampered";
            using var badCsrf = await client.PostAsync("/Customer/Checkout/Submit", new FormUrlEncodedContent(badCsrfFields));
            Check("checkout POST with invalid CSRF blocked", badCsrf.StatusCode == HttpStatusCode.BadRequest);
            var invalidProvince = Fields();
            invalidProvince["ProvinceOrCity"] = "Unknown province";
            invalidProvince["__RequestVerificationToken"] = csrf;
            using var rejectedProvince = await client.PostAsync("/Customer/Checkout/Submit", new FormUrlEncodedContent(invalidProvince));
            var rejectedHtml = await rejectedProvince.Content.ReadAsStringAsync();
            Check("tampered province rejected and value retained", rejectedProvince.StatusCode == HttpStatusCode.OK &&
                WebUtility.HtmlDecode(rejectedHtml).Contains("Unknown province") &&
                WebUtility.HtmlDecode(rejectedHtml).Contains("63 địa phương lịch sử"));
            var fields = Fields(); fields["__RequestVerificationToken"] = csrf;
            using var submitted = await client.PostAsync("/Customer/Checkout/Submit", new FormUrlEncodedContent(fields));
            Check("HTTP checkout redirects after valid submission", submitted.StatusCode == HttpStatusCode.Redirect &&
                submitted.Headers.Location?.ToString().Contains("Success") == true);
            using var confirmation = await client.GetAsync(submitted.Headers.Location);
            var confirmationHtml = await confirmation.Content.ReadAsStringAsync();
            Check("confirmation displays real order code", confirmation.StatusCode == HttpStatusCode.OK &&
                confirmationHtml.Contains("Đã gửi yêu cầu đặt in") && confirmationHtml.Contains("ICH-"));
            var httpOrder = await freshDb.Orders.AsNoTracking().OrderByDescending(row => row.Id).FirstAsync();
            using var refreshedConfirmation = await client.GetAsync(submitted.Headers.Location);
            Check("refresh confirmation does not create another order",
                refreshedConfirmation.StatusCode == HttpStatusCode.OK &&
                await freshDb.Orders.CountAsync(row => row.CheckoutToken == httpOrder.CheckoutToken) == 1);
            Check("HTTP ignores spoofed user, fee and status", httpOrder.UserId == "customer-a" &&
                httpOrder.ShippingFeeAmountSnapshot == 88_000 && httpOrder.Status == OrderStatus.PendingReview);
            using var css = await client.GetAsync("/css/checkout.css");
            Check("checkout CSS served", css.StatusCode == HttpStatusCode.OK);
            using var loginB = await client.GetAsync("/test-login/customer-b");
            using var foreignReceipt = await client.GetAsync($"/Customer/Checkout/Success/{httpOrder.Id}");
            Check("foreign confirmation HTTP returns 404", foreignReceipt.StatusCode == HttpStatusCode.NotFound);

            await AddReadyCartAsync("customer-a");
            await AddReadyCartAsync("customer-b");
            var aRaceToken = (await orders.GetPreviewAsync("customer-a", default)).CheckoutToken;
            var bRaceToken = (await orders.GetPreviewAsync("customer-b", default)).CheckoutToken;
            var aRaceInput = Input(aRaceToken);
            var bRaceInput = Input(bRaceToken); bRaceInput.Email = "b@example.test";
            await using (var firstDb = new AppDbContext(freshOptions))
            await using (var secondDb = new AppDbContext(freshOptions))
            {
                var pair = await Task.WhenAll(Orders(firstDb).CreateAsync("customer-a", aRaceInput, default),
                    Orders(secondDb).CreateAsync("customer-b", bRaceInput, default));
                var raceOrders = await freshDb.Orders.AsNoTracking()
                    .Where(row => row.CheckoutToken == aRaceToken || row.CheckoutToken == bRaceToken)
                    .ToListAsync();
                Check("simultaneous users receive distinct order codes", pair.All(result =>
                    result.Status == CheckoutStatus.Created) && raceOrders.Count == 2 &&
                    raceOrders[0].OrderCode != raceOrders[1].OrderCode);
            }

            using var resetDenied = await client.GetAsync("/test-preview/reset/empty");
            Check("preview reset requires fixture Customer A", resetDenied.StatusCode == HttpStatusCode.Forbidden);
            using var loginAgain = await client.GetAsync("/test-login/customer-a");
            using var resetEmpty = await client.GetAsync("/test-preview/reset/empty");
            Check("preview empty cart reset", resetEmpty.StatusCode == HttpStatusCode.Redirect &&
                !await freshDb.CartItems.AnyAsync(row => row.UserId == "customer-a"));
            using var resetSingle = await client.GetAsync("/test-preview/reset/single");
            Check("preview single product reset", resetSingle.StatusCode == HttpStatusCode.Redirect &&
                await freshDb.CartItems.CountAsync(row => row.UserId == "customer-a") == 1 &&
                (await orders.GetPreviewAsync("customer-a", default)).Blockers.Count == 0);
            var singleCartHtml = WebUtility.HtmlDecode(await client.GetStringAsync("/Cart"));
            Check("Cart one-sided file labels omit revision and review text",
                singleCartHtml.Contains("Mặt trước") && singleCartHtml.Contains("Đã đủ 1 thiết kế") &&
                !singleCartHtml.Contains("· V1 ·") && !singleCartHtml.Contains("Chờ duyệt"));
            var longFile = await freshDb.DesignFiles.SingleAsync(file => file.CartItemId != null &&
                freshDb.CartItems.Any(item => item.Id == file.CartItemId && item.UserId == "customer-a"));
            longFile.OriginalFileName = new string('a', 130) + ".png";
            await freshDb.SaveChangesAsync();
            var longCartHtml = await client.GetStringAsync("/Cart");
            Check("Cart retains complete long filename and review metadata",
                longCartHtml.Contains(longFile.OriginalFileName) &&
                longFile.VersionNumber == 1 && longFile.ReviewStatus == DesignReviewStatus.Pending);
            longFile.OriginalFileName = "<img src=x onerror=alert(1)>.png";
            var injectedCart = await freshDb.CartItems.SingleAsync(row => row.Id == longFile.CartItemId);
            injectedCart.CustomerNote = "<script>alert(1)</script>";
            await freshDb.SaveChangesAsync();
            var encodedCartHtml = await client.GetStringAsync("/Cart");
            Check("Cart encodes hostile filename and note as text", encodedCartHtml.Contains("&lt;img") &&
                encodedCartHtml.Contains("&lt;script") &&
                !encodedCartHtml.Contains("<img src=x onerror=alert(1)>") &&
                !encodedCartHtml.Contains("<script>alert(1)</script>"));
            using var resetMissing = await client.GetAsync("/test-preview/reset/missing-design");
            Check("preview missing design reset", resetMissing.StatusCode == HttpStatusCode.Redirect &&
                (await orders.GetPreviewAsync("customer-a", default)).Blockers.Any(reason =>
                    reason.Contains("thiếu file thiết kế")));
            var missingCartHtml = WebUtility.HtmlDecode(await client.GetStringAsync("/Cart"));
            Check("Cart identifies missing front file", missingCartHtml.Contains("Mặt trước") &&
                missingCartHtml.Contains("Chưa có thiết kế") && missingCartHtml.Contains("0/1 thiết kế") && !missingCartHtml.Contains("Đã đủ 1 thiết kế"));
            using var resetMultiple = await client.GetAsync("/test-preview/reset/multiple");
            var multiplePreview = await orders.GetPreviewAsync("customer-a", default);
            var multipleIds = await freshDb.CartItems.Where(row => row.UserId == "customer-a")
                .Select(row => row.Id).ToArrayAsync();
            Check("preview multiple options and required design sides", resetMultiple.StatusCode ==
                HttpStatusCode.Redirect && multipleIds.Length == 3 &&
                await freshDb.DesignFiles.CountAsync(file => file.CartItemId != null &&
                    multipleIds.Contains(file.CartItemId.Value)) == 4 && multiplePreview.Blockers.Count == 0);
            var multipleCartHtml = WebUtility.HtmlDecode(await client.GetStringAsync("/Cart"));
            Check("Cart two-sided file labels and compact completion", multipleCartHtml.Contains("Mặt sau") &&
                multipleCartHtml.Contains("Đã đủ 2 thiết kế") && !multipleCartHtml.Contains("· V1 ·"));
            var firstReviewOrder = await orders.CreateAsync("customer-a", Input(multiplePreview.CheckoutToken), default);
            using var repeatReset = await client.GetAsync("/test-preview/reset/multiple");
            var repeatPreview = await orders.GetPreviewAsync("customer-a", default);
            var secondReviewOrder = await orders.CreateAsync("customer-a", Input(repeatPreview.CheckoutToken), default);
            Check("preview reset permits repeated checkout", firstReviewOrder.Status == CheckoutStatus.Created &&
                secondReviewOrder.Status == CheckoutStatus.Created &&
                firstReviewOrder.OrderId != secondReviewOrder.OrderId);

            if (args.Contains("--preview", StringComparer.Ordinal))
            {
                using var initialScenario = await client.GetAsync("/test-preview/reset/multiple");
                if (!args.Contains("--preview-once", StringComparer.Ordinal))
                {
                    Console.WriteLine($"Preview Customer A: {address}/test-login/customer-a");
                    Console.WriteLine($"Preview Customer B: {address}/test-login/customer-b");
                    Console.WriteLine($"Preview empty: {address}/test-preview/reset/empty");
                    Console.WriteLine($"Preview single: {address}/test-preview/reset/single");
                    Console.WriteLine($"Preview multiple: {address}/test-preview/reset/multiple");
                    Console.WriteLine($"Preview missing design: {address}/test-preview/reset/missing-design");
                    Console.WriteLine("Press Ctrl+C to stop this isolated SQLite checkout host.");
                    await app.WaitForShutdownAsync();
                }
            }
        }
        finally { await app.StopAsync(); await app.DisposeAsync(); }
        Check("fresh SQLite foreign keys valid after checkout", await ForeignKeysValidAsync(freshPath));
    }
}
finally
{
    var resolved = Path.GetFullPath(testDirectory);
    var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar);
    if (!resolved.StartsWith(tempRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
        !Path.GetFileName(resolved).StartsWith("ichigo-checkout-", StringComparison.Ordinal))
        throw new InvalidOperationException("Refusing to clean a path outside the isolated checkout test directory.");
    SqliteConnection.ClearAllPools();
    Directory.Delete(resolved, recursive: true);
}

Console.WriteLine($"{results.Count(item => item.Passed)}/{results.Count} checkout checks passed");
Environment.ExitCode = results.All(item => item.Passed) ? 0 : 1;

static async Task<bool> ForeignKeysValidAsync(string path)
{
    await using var connection = new SqliteConnection($"Data Source={path};Foreign Keys=True");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = "PRAGMA foreign_key_check";
    await using var reader = await command.ExecuteReaderAsync();
    return !await reader.ReadAsync();
}
static async Task CaptureF22ScreenshotAsync(string url, string path, int width, int height)
{
    var browser = new[]
    {
        @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
        @"C:\Program Files\Google\Chrome\Application\chrome.exe"
    }.FirstOrDefault(File.Exists);
    if (browser is null) throw new FileNotFoundException("No installed Edge or Chrome browser was found.");
    var start = new ProcessStartInfo(browser)
    {
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardError = true,
        RedirectStandardOutput = true
    };
    var profileDirectory = Path.Combine(Path.GetTempPath(), "ichigo-browser-" + Guid.NewGuid().ToString("N"));
    foreach (var argument in new[]
    {
        "--headless=new", "--disable-gpu", "--no-sandbox", "--hide-scrollbars", $"--window-size={width},{height}",
        $"--user-data-dir={profileDirectory}", $"--screenshot={path}", "--virtual-time-budget=2500", "--no-first-run", url
    }) start.ArgumentList.Add(argument);
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Browser did not start.");
    try
    {
        var errorOutput = process.StandardError.ReadToEndAsync();
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
        if (process.ExitCode != 0 || !File.Exists(path) || new FileInfo(path).Length == 0)
            throw new InvalidOperationException($"Browser failed (exit {process.ExitCode}) to capture screenshot for {url}. {await errorOutput} {await standardOutput}");
    }
    finally
    {
        if (process.HasExited && Directory.Exists(profileDirectory))
            Directory.Delete(profileDirectory, recursive: true);
    }
}

public sealed class ConcurrentStartBarrier(int expectedRequests)
{
    private readonly TaskCompletionSource _allArrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrivals;

    public int Arrivals => Volatile.Read(ref _arrivals);

    public async Task ArriveAndWaitAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _arrivals) >= expectedRequests)
            _allArrived.TrySetResult();
        await _allArrived.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }
}

public sealed class CheckoutTestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Test-User"].ToString();
        if (string.IsNullOrEmpty(userId)) userId = Request.Query["test-user"].ToString();
        if (string.IsNullOrEmpty(userId)) userId = Request.Cookies["CheckoutTestUser"];
        var requestedRole = Request.Headers["X-Test-Role"].ToString();
        if (string.IsNullOrEmpty(requestedRole)) requestedRole = Request.Query["test-role"].ToString();
        var role = userId switch
        {
            "customer-a" or "customer-b" => "Customer",
            "admin-test" when requestedRole == "Admin" => "Admin",
            "staff-test" when requestedRole == "Staff" => "Staff",
            _ => null
        };
        if (role is null)
            return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, userId!), new Claim(ClaimTypes.Role, role!)], "Test");
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), "Test")));
    }
}

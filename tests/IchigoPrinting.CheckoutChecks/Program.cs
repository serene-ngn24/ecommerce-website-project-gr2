using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Controllers;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

var results = new List<(string Name, bool Passed)>();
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
            new ApplicationUser { Id = "customer-b", UserName = "customer-b", Email = "b@example.test" });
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
        builder.Services.AddAuthorization();
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSingleton<IDataProtectionProvider>(_ => new EphemeralDataProtectionProvider());
        builder.Services.AddDbContext<AppDbContext>(settings =>
            settings.UseSqlite($"Data Source={freshPath};Foreign Keys=True"));
        builder.Services.AddScoped<ProductCatalog>();
        builder.Services.AddScoped<CartService>();
        builder.Services.AddScoped<OrderService>();
        builder.Services.AddScoped<QuoteVouchers>();
        builder.Services.AddScoped<QuotationService>();
        builder.Services.AddScoped<DesignStorage>();
        builder.Services.AddScoped<CartDesignService>();
        builder.Services.AddSingleton<CartAddRegistry>();
        builder.Services.AddIdentityCore<ApplicationUser>().AddRoles<Microsoft.AspNetCore.Identity.IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        builder.Services.AddSingleton<ShippingRegionResolver>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<BlogPosts>();
        var app = builder.Build();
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
            var address = app.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()!.Addresses.Single();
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
public sealed class CheckoutTestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Test-User"].ToString();
        if (string.IsNullOrEmpty(userId)) userId = Request.Cookies["CheckoutTestUser"];
        var requestedRole = Request.Headers["X-Test-Role"].ToString();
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

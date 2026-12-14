using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum CheckoutStatus
{
    Created, Existing, Invalid, EmptyCart, CartChanged, MissingDesign, InvalidRegion,
    Conflict, CodeExhausted
}

public sealed record CheckoutResult(CheckoutStatus Status, int? OrderId = null, string? Message = null);

public sealed class OrderService(AppDbContext db, CartService cart,
    IDataProtectionProvider protection, TimeProvider clock, ILogger<OrderService> logger,
    ShippingRegionResolver? resolver = null, DesignStorage? storage = null, GhnShipping? carrier = null)
{
    private readonly IDataProtector tokenProtector = protection.CreateProtector("IchigoPrinting.Checkout.V1");
    private static readonly TimeZoneInfo OrderCodeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Bangkok");

    public async Task<CheckoutPreview> GetPreviewAsync(string userId, CancellationToken cancellationToken)
    {
        var cartPage = await cart.GetPageAsync(userId, false, cancellationToken);
        var regions = await db.ShippingFees.AsNoTracking().Where(fee => fee.IsActive)
            .OrderBy(fee => fee.RegionCode)
            .Select(fee => new ShippingRegionChoice(fee.RegionCode, fee.RegionName, fee.FeeAmount))
            .ToListAsync(cancellationToken);
        var blockers = await GetCartBlockersAsync(userId, cartPage, regions, cancellationToken);
        var fingerprint = await FingerprintAsync(userId, cartPage, regions, cancellationToken);
        var token = tokenProtector.Protect(JsonSerializer.Serialize(
            new CheckoutTokenPayload(userId, Guid.NewGuid().ToString("N"), fingerprint)));
        var carrierShipping = carrier?.IsConfigured == true;
        return new CheckoutPreview(cartPage, regions, token, blockers,
            !carrierShipping && resolver?.IsConfigured == true, carrierShipping);
    }

    public async Task<CheckoutResult> CreateAsync(string userId, CheckoutInput input,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId) || !Validator.TryValidateObject(input,
                new ValidationContext(input), [], validateAllProperties: true))
            return new(CheckoutStatus.Invalid);

        CheckoutTokenPayload? payload;
        try { payload = JsonSerializer.Deserialize<CheckoutTokenPayload>(tokenProtector.Unprotect(input.CheckoutToken)); }
        catch (Exception exception) when (exception is CryptographicException or JsonException or FormatException)
        {
            return new(CheckoutStatus.Invalid, Message: "Phiên checkout không hợp lệ. Hãy xem lại giỏ hàng.");
        }
        if (payload is null || payload.UserId != userId || payload.Nonce?.Length != 32 ||
            payload.Fingerprint?.Length != 64 ||
            !payload.Fingerprint.All(char.IsAsciiHexDigit)) return new(CheckoutStatus.Invalid);

        var normalized = Normalize(input);
        // GHN is called once, outside the database transaction. The fee is never taken from the browser.
        GhnFeeQuote? carrierQuote = null;
        if (carrier?.IsConfigured == true)
        {
            if (input.CarrierProvinceId is not int provinceId || input.CarrierWardId is not int wardId)
                return new(CheckoutStatus.InvalidRegion, Message: "Chọn tỉnh/thành phố và phường/xã giao hàng.");
            var quantity = (await cart.GetPageAsync(userId, false, cancellationToken)).TotalQuantity;
            carrierQuote = await carrier.QuoteAsync(provinceId, wardId, normalized.AddressLine, quantity, cancellationToken);
            if (carrierQuote.Fee is null)
                return new(CheckoutStatus.InvalidRegion, Message: GhnShipping.Describe(carrierQuote.Status));
            normalized.ProvinceOrCity = carrierQuote.Province!.Name;
            normalized.Ward = carrierQuote.Ward!.Name;
            normalized.ShippingRegionCode = carrierQuote.RegionCode;
        }
        var automaticShipping = carrierQuote is not null || resolver?.IsConfigured == true;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                var existing = await db.Orders.AsNoTracking()
                    .SingleOrDefaultAsync(order => order.UserId == userId &&
                        order.CheckoutToken == input.CheckoutToken, cancellationToken);
                if (existing is not null)
                    return SameRequest(existing, normalized, automaticShipping)
                        ? new(CheckoutStatus.Existing, existing.Id)
                        : new(CheckoutStatus.Conflict, Message: "Token này đã dùng với thông tin giao hàng khác.");

                if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive,
                        cancellationToken)) return new(CheckoutStatus.Invalid);

                var preview = await GetPreviewAsync(userId, cancellationToken);
                if (preview.Cart.Items.Count == 0) return new(CheckoutStatus.EmptyCart);
                var currentFingerprint = await FingerprintAsync(userId, preview.Cart, preview.Regions,
                    cancellationToken);
                if (!CryptographicOperations.FixedTimeEquals(
                        Convert.FromHexString(payload.Fingerprint), Convert.FromHexString(currentFingerprint)))
                    return new(CheckoutStatus.CartChanged, Message: "Giỏ hàng, giá hoặc bảng phí đã thay đổi. Hãy xem lại trước khi gửi.");
                if (preview.Blockers.Count > 0)
                    return new(CheckoutStatus.MissingDesign, Message: string.Join(" ", preview.Blockers));

                string shippingCode;
                long shippingFee;
                if (carrierQuote is not null)
                {
                    shippingCode = carrierQuote.RegionCode;
                    shippingFee = carrierQuote.Fee!.Value;
                }
                else
                {
                    if (resolver?.IsConfigured != true) return new(CheckoutStatus.InvalidRegion,
                        Message: "Chưa cấu hình vùng giao hàng được duyệt cho môi trường này.");
                    var resolved = resolver.Resolve(normalized.ProvinceOrCity, normalized.Ward,
                        normalized.AddressLine, preview.Regions);
                    if (resolved.Region is null) return new(CheckoutStatus.InvalidRegion,
                        Message: "Chưa xác định được phí giao hàng cho địa chỉ này. Vui lòng kiểm tra địa chỉ.");
                    normalized.ShippingRegionCode = resolved.Region.Code;
                    var shipping = await db.ShippingFees.AsNoTracking()
                        .SingleOrDefaultAsync(fee => fee.RegionCode == normalized.ShippingRegionCode && fee.IsActive,
                            cancellationToken);
                    if (shipping is null) return new(CheckoutStatus.InvalidRegion);
                    shippingCode = shipping.RegionCode;
                    shippingFee = shipping.FeeAmount;
                }
                if (preview.Cart.Subtotal + shippingFee > long.MaxValue)
                    return new(CheckoutStatus.Invalid, Message: "Tổng dự kiến vượt giới hạn hệ thống.");

                var code = await NextOrderCodeAsync(cancellationToken);
                if (code is null) return new(CheckoutStatus.CodeExhausted);
                var now = clock.GetUtcNow().UtcDateTime;
                var order = new Order
                {
                    OrderCode = code, UserId = userId, CheckoutToken = input.CheckoutToken,
                    RecipientName = normalized.RecipientName, PhoneNumber = normalized.PhoneNumber,
                    Email = normalized.Email, ProvinceOrCity = normalized.ProvinceOrCity,
                    Ward = normalized.Ward ?? "", AddressLine = normalized.AddressLine,
                    ShippingRegionCodeSnapshot = shippingCode,
                    ShippingFeeAmountSnapshot = shippingFee,
                    RequestedVoucherCode = normalized.RequestedVoucherCode,
                    CustomerNote = normalized.CustomerNote,
                    Status = OrderStatus.PendingReview, CreatedAt = now
                };
                db.Orders.Add(order);
                await db.SaveChangesAsync(cancellationToken);

                var cartRows = await db.CartItems.Where(item => item.UserId == userId)
                    .OrderBy(item => item.Id).ToListAsync(cancellationToken);
                var linesById = preview.Cart.Items.ToDictionary(line => line.Id);
                foreach (var item in cartRows)
                {
                    var line = linesById[item.Id];
                    var option = await db.ProductOptions.AsNoTracking()
                        .SingleAsync(value => value.Id == item.ProductOptionId, cancellationToken);
                    var product = await db.Products.AsNoTracking()
                        .SingleAsync(value => value.Id == option.ProductId, cancellationToken);
                    var orderItem = new OrderItem { OrderId = order.Id, ProductId = product.Id, CreatedAt = now };
                    db.OrderItems.Add(orderItem);
                    await db.SaveChangesAsync(cancellationToken);
                    var revision = new OrderItemRevision
                    {
                        OrderItemId = orderItem.Id, ProductId = product.Id,
                        ProductOptionId = option.Id, RevisionNumber = 1,
                        ProductNameSnapshot = product.Name, SizeSnapshot = option.Size,
                        MaterialSnapshot = option.Material, PrintSidesSnapshot = option.PrintSides,
                        ReferenceUnitPriceSnapshot = line.ReferenceUnitPrice,
                        Quantity = item.Quantity, CustomerNote = item.CustomerNote,
                        ReviewStatus = DesignReviewStatus.Pending, CreatedByUserId = userId, CreatedAt = now
                    };
                    db.OrderItemRevisions.Add(revision);
                    await db.SaveChangesAsync(cancellationToken);
                    var allFiles = await db.DesignFiles.AsNoTracking()
                        .Where(file => file.CartItemId == item.Id).ToListAsync(cancellationToken);
                    foreach (var file in allFiles.GroupBy(file => file.Side)
                                 .Select(group => group.OrderByDescending(file => file.VersionNumber)
                                     .ThenByDescending(file => file.Id).First()))
                    {
                        db.DesignFiles.Add(new DesignFile
                        {
                            CartItemId = null, OrderItemRevisionId = revision.Id,
                            Side = file.Side, VersionNumber = 1,
                            OriginalFileName = file.OriginalFileName, StorageKey = file.StorageKey,
                            ContentType = file.ContentType, FileSize = file.FileSize,
                            ContentHash = file.ContentHash, UploadedByUserId = file.UploadedByUserId,
                            UploadedAt = file.UploadedAt, CreatedAt = now,
                            ReviewStatus = DesignReviewStatus.Pending
                        });
                    }
                }

                db.OrderStatusHistory.Add(new OrderStatusHistory
                {
                    OrderId = order.Id, PreviousStatus = null, NewStatus = OrderStatus.PendingReview,
                    ChangedByUserId = userId, ChangedAt = now
                });
                await db.SaveChangesAsync(cancellationToken);
                db.CartItems.RemoveRange(cartRows);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new(CheckoutStatus.Created, order.Id);
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogInformation(exception, "Cart changed while checking out for user {UserId}", userId);
                db.ChangeTracker.Clear();
                return new(CheckoutStatus.CartChanged);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqliteException sqlite &&
                sqlite.SqliteErrorCode is 5 or 6 or 19)
            {
                logger.LogWarning(exception, "Checkout write conflict, attempt {Attempt}", attempt + 1);
                db.ChangeTracker.Clear();
            }
            catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
            {
                logger.LogWarning(exception, "SQLite checkout busy, attempt {Attempt}", attempt + 1);
                db.ChangeTracker.Clear();
            }
            if (attempt < 2) await Task.Delay(40 * (attempt + 1), cancellationToken);
        }
        return new(CheckoutStatus.Conflict, Message: "Yêu cầu đang được xử lý hoặc dữ liệu đã thay đổi. Hãy thử lại.");
    }

    public async Task<CheckoutReceipt?> GetReceiptAsync(string userId, int orderId,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(value => value.Id == orderId && value.UserId == userId)
            .Select(value => new { value.Id, value.OrderCode, value.Status,
                value.CreatedAt, value.ShippingFeeAmountSnapshot })
            .SingleOrDefaultAsync(cancellationToken);
        if (order is null) return null;
        var lines = await (from item in db.OrderItems.AsNoTracking()
                           join revision in db.OrderItemRevisions.AsNoTracking() on item.Id equals revision.OrderItemId
                           join product in db.Products.AsNoTracking() on revision.ProductId equals product.Id into products
                           from product in products.DefaultIfEmpty()
                           where item.OrderId == orderId && revision.RevisionNumber == 1
                           orderby item.Id
                           select new CheckoutReceiptLine(revision.ProductNameSnapshot,
                               revision.SizeSnapshot, revision.MaterialSnapshot,
                               revision.PrintSidesSnapshot, revision.Quantity,
                               revision.ReferenceUnitPriceSnapshot, product == null ? null : product.ImagePath))
            .ToListAsync(cancellationToken);
        return new(order.Id, order.OrderCode, order.Status, order.CreatedAt,
            order.ShippingFeeAmountSnapshot, lines);
    }

    public async Task<ShippingResolution> EstimateShippingAsync(string province, string ward,
        string address, CancellationToken cancellationToken)
    {
        if (resolver?.IsConfigured != true) return new("unconfigured", null);
        var regions = await db.ShippingFees.AsNoTracking().Where(row => row.IsActive)
            .Select(row => new ShippingRegionChoice(row.RegionCode, row.RegionName, row.FeeAmount))
            .ToListAsync(cancellationToken);
        return resolver.Resolve(province, ward, address, regions);
    }

    private async Task<IReadOnlyList<string>> GetCartBlockersAsync(string userId, CartPage page,
        IReadOnlyList<ShippingRegionChoice> regions, CancellationToken cancellationToken)
    {
        var blockers = new List<string>();
        if (page.Items.Count == 0) blockers.Add("Giỏ hàng đang trống.");
        if (carrier?.IsConfigured != true)
        {
            if (regions.Count == 0) blockers.Add("Chưa có khu vực giao hàng đang hoạt động.");
            if (resolver?.IsConfigured != true) blockers.Add("Chưa cấu hình quy tắc vùng giao hàng được duyệt.");
        }
        var ids = page.Items.Select(line => line.Id).ToArray();
        var files = await db.DesignFiles.AsNoTracking()
            .Where(file => file.CartItemId != null && ids.Contains(file.CartItemId.Value))
            .ToListAsync(cancellationToken);
        foreach (var line in page.Items)
        {
            if (!line.IsAvailable || line.Quantity <= 0)
                blockers.Add($"{line.ProductName}: quy cách hoặc số lượng không còn hợp lệ.");
            var current = files.Where(file => file.CartItemId == line.Id)
                .GroupBy(file => file.Side)
                .Select(group => group.OrderByDescending(file => file.VersionNumber).ThenByDescending(file => file.Id).First())
                .ToArray();
            if (!current.Any(file => file.Side == PrintSide.Front) ||
                (line.PrintSides == 2 && !current.Any(file => file.Side == PrintSide.Back)))
                blockers.Add($"{line.ProductName}: thiếu file thiết kế cho mặt in bắt buộc.");
            if (current.Any(file => file.UploadedByUserId != userId))
                blockers.Add($"{line.ProductName}: file thiết kế không thuộc tài khoản này.");
            if (storage is not null)
                foreach (var file in current)
                    if (!await storage.VerifyAsync(file, cancellationToken))
                        blockers.Add($"{line.ProductName}: file thiết kế vật lý bị thiếu hoặc sai hash.");
        }
        return blockers;
    }

    private async Task<string> FingerprintAsync(string userId, CartPage page,
        IReadOnlyList<ShippingRegionChoice> regions, CancellationToken cancellationToken)
    {
        var optionIds = await db.CartItems.AsNoTracking().Where(item => item.UserId == userId)
            .OrderBy(item => item.Id).Select(item => new { item.Id, item.ProductOptionId })
            .ToListAsync(cancellationToken);
        var ids = page.Items.Select(item => item.Id).ToArray();
        var files = await db.DesignFiles.AsNoTracking()
            .Where(file => file.CartItemId != null && ids.Contains(file.CartItemId.Value))
            .OrderBy(file => file.CartItemId).ThenBy(file => file.Side)
            .ThenBy(file => file.VersionNumber).ThenBy(file => file.Id)
            .Select(file => new { file.Id, file.CartItemId, file.Side, file.VersionNumber,
                file.StorageKey, file.ContentHash, file.UploadedByUserId })
            .ToListAsync(cancellationToken);
        var canonical = JsonSerializer.Serialize(new
        {
            Items = page.Items.Select(item => new { item.Id, item.Quantity, item.ConcurrencyToken,
                item.CurrentUnitPrice, item.ReferenceUnitPrice }).ToArray(),
            Options = optionIds,
            Files = files,
            Shipping = regions.Select(region => new { region.Code, region.FeeAmount }).ToArray()
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    private async Task<string?> NextOrderCodeAsync(CancellationToken cancellationToken)
    {
        var localDate = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), OrderCodeZone).ToString("yyyyMMdd");
        var prefix = $"ICH-{localDate}-";
        var existing = await db.Orders.AsNoTracking().Where(order => order.OrderCode.StartsWith(prefix))
            .Select(order => order.OrderCode).ToListAsync(cancellationToken);
        var latest = existing.Select(code => code[prefix.Length..])
            .Where(suffix => suffix.Length == 3 && suffix.All(char.IsAsciiDigit))
            .Select(int.Parse).DefaultIfEmpty(0).Max();
        var next = latest + 1;
        return next <= 999 ? prefix + next.ToString("D3") : null;
    }

    private static CheckoutInput Normalize(CheckoutInput input) => new()
    {
        RecipientName = input.RecipientName.Trim(), PhoneNumber = input.PhoneNumber.Trim(),
        Email = input.Email.Trim(), ProvinceOrCity = input.ProvinceOrCity.Trim(),
        Ward = input.Ward?.Trim() ?? "", AddressLine = input.AddressLine.Trim(),
        ShippingRegionCode = input.ShippingRegionCode.Trim(),
        RequestedVoucherCode = string.IsNullOrWhiteSpace(input.RequestedVoucherCode)
            ? null : input.RequestedVoucherCode.Trim().ToUpperInvariant(),
        CustomerNote = string.IsNullOrWhiteSpace(input.CustomerNote) ? null : input.CustomerNote.Trim(),
        CheckoutToken = input.CheckoutToken
    };

    private static bool SameRequest(Order order, CheckoutInput input, bool automatic) =>
        order.RecipientName == input.RecipientName && order.PhoneNumber == input.PhoneNumber &&
        order.Email == input.Email && order.ProvinceOrCity == input.ProvinceOrCity &&
        order.Ward == input.Ward && order.AddressLine == input.AddressLine &&
        (automatic || order.ShippingRegionCodeSnapshot == input.ShippingRegionCode) &&
        order.RequestedVoucherCode == input.RequestedVoucherCode && order.CustomerNote == input.CustomerNote;

    private sealed record CheckoutTokenPayload(string UserId, string Nonce, string Fingerprint);
}

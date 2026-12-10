using System.Security.Cryptography;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class CustomerCheckout(AppDbContext db, IWebHostEnvironment environment, TimeProvider clock)
{
    private const long MaximumFileBytes = 20L * 1024 * 1024;
    private const long MaximumTotalFileBytes = 120L * 1024 * 1024;
    private readonly string designDirectory = Path.GetFullPath(
        Path.Combine(environment.ContentRootPath, "App_Data", "CustomerDesignFiles"));

    public async Task<int> SubmitAsync(string userId, CheckoutRequestViewModel form, CancellationToken ct)
    {
        form.ContactName = form.ContactName.Trim();
        form.ContactPhone = form.ContactPhone.Trim();
        form.ContactEmail = form.ContactEmail.Trim();
        form.RecipientName = form.RecipientName.Trim();
        form.RecipientPhone = form.RecipientPhone.Trim();
        form.ProvinceOrCity = form.ProvinceOrCity.Trim();
        form.Ward = form.Ward.Trim();
        form.AddressLine = form.AddressLine.Trim();
        form.CustomerNote = form.CustomerNote?.Trim();

        if (form.Items is null || form.Items.Count == 0 || form.Items.Any(item => item.ProductOptionId <= 0 || item.Quantity <= 0) ||
            form.Items.Select(item => item.ProductOptionId).Distinct().Count() != form.Items.Count)
            throw new CheckoutValidationException("Giỏ hàng không hợp lệ. Vui lòng quay lại giỏ và kiểm tra sản phẩm.");
        if (form.Items.Sum(item => (item.FrontFile?.Length ?? 0) + (item.BackFile?.Length ?? 0)) > MaximumTotalFileBytes)
            throw new CheckoutValidationException("Tổng dung lượng file trong một yêu cầu không được vượt quá 120 MB.");
        if (!Guid.TryParseExact(form.CheckoutToken, "N", out _))
            throw new CheckoutValidationException("Phiên gửi yêu cầu không hợp lệ. Vui lòng tải lại trang.");

        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, ct)
            ?? throw new CheckoutValidationException("Không tìm thấy tài khoản khách hàng.");
        if (!string.Equals(user.Email, form.ContactEmail, StringComparison.OrdinalIgnoreCase))
            throw new CheckoutValidationException("Email liên hệ phải trùng với email tài khoản đang đăng nhập.");

        var now = clock.GetUtcNow().UtcDateTime;
        var ids = form.Items.Select(item => item.ProductOptionId).ToArray();
        var options = await db.ProductOptions.AsNoTracking()
            .Where(option => ids.Contains(option.Id) && option.IsActive && option.Product.IsActive && option.Product.Category.IsActive)
            .Select(option => new
            {
                option.Id, option.ProductId, option.Size, option.Material, option.PrintSides,
                option.ReferencePrice, ProductName = option.Product.Name
            }).ToListAsync(ct);
        if (options.Count != form.Items.Count)
            throw new CheckoutValidationException("Một sản phẩm hoặc quy cách trong giỏ không còn bán. Hãy cập nhật giỏ hàng.");

        var uploads = new List<StoredDesign>();
        var committed = false;
        try
        {
            for (var index = 0; index < form.Items.Count; index++)
            {
                var item = form.Items[index];
                var option = options.Single(entry => entry.Id == item.ProductOptionId);
                if (item.FrontFile is null || item.FrontFile.Length == 0)
                    throw new CheckoutValidationException($"Vui lòng tải file thiết kế mặt trước cho {option.ProductName}.");
                if (option.PrintSides == 2 && (item.BackFile is null || item.BackFile.Length == 0))
                    throw new CheckoutValidationException($"Quy cách in hai mặt cần file thiết kế mặt sau cho {option.ProductName}.");

                uploads.Add(await SaveDesignAsync(item.FrontFile, index, PrintSide.Front, ct));
                if (item.BackFile is { Length: > 0 } backFile)
                    uploads.Add(await SaveDesignAsync(backFile, index, PrintSide.Back, ct));
            }

            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (!string.Equals(user.PhoneNumber, form.ContactPhone, StringComparison.Ordinal))
            {
                user.PhoneNumber = form.ContactPhone;
                user.PhoneNumberConfirmed = false;
            }
            user.FullName = form.ContactName;

            var order = new Order
            {
                OrderCode = $"IP{now:yyyyMMddHHmmss}{Guid.NewGuid():N}"[..24].ToUpperInvariant(),
                UserId = userId,
                CheckoutToken = form.CheckoutToken,
                RecipientName = form.RecipientName,
                PhoneNumber = form.RecipientPhone,
                Email = user.Email!,
                ProvinceOrCity = form.ProvinceOrCity,
                Ward = form.Ward,
                AddressLine = form.AddressLine,
                Status = OrderStatus.PendingReview,
                CustomerNote = form.CustomerNote,
                CreatedAt = now,
                ConcurrencyToken = Guid.NewGuid().ToString("N")
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync(ct);

            foreach (var item in form.Items)
            {
                var option = options.Single(entry => entry.Id == item.ProductOptionId);
                var orderItem = new OrderItem { OrderId = order.Id, ProductId = option.ProductId, CreatedAt = now };
                db.OrderItems.Add(orderItem);
                await db.SaveChangesAsync(ct);

                var revision = new OrderItemRevision
                {
                    OrderItemId = orderItem.Id,
                    ProductId = option.ProductId,
                    ProductOptionId = option.Id,
                    RevisionNumber = 1,
                    ProductNameSnapshot = option.ProductName,
                    SizeSnapshot = option.Size,
                    MaterialSnapshot = option.Material,
                    PrintSidesSnapshot = option.PrintSides,
                    ReferenceUnitPriceSnapshot = option.ReferencePrice,
                    Quantity = item.Quantity,
                    ReviewStatus = DesignReviewStatus.Pending,
                    CreatedByUserId = userId,
                    CreatedAt = now
                };
                db.OrderItemRevisions.Add(revision);
                await db.SaveChangesAsync(ct);

                foreach (var upload in uploads.Where(file => file.ItemIndex == form.Items.IndexOf(item)))
                {
                    db.DesignFiles.Add(new DesignFile
                    {
                        OrderItemRevisionId = revision.Id,
                        Side = upload.Side,
                        VersionNumber = 1,
                        OriginalFileName = upload.OriginalFileName,
                        StorageKey = upload.StorageKey,
                        ContentType = upload.ContentType,
                        FileSize = upload.FileSize,
                        ContentHash = upload.ContentHash,
                        ReviewStatus = DesignReviewStatus.Pending,
                        UploadedByUserId = userId,
                        UploadedAt = now,
                        CreatedAt = now
                    });
                }
            }

            db.OrderStatusHistory.Add(new OrderStatusHistory
            {
                OrderId = order.Id,
                NewStatus = OrderStatus.PendingReview,
                ChangedByUserId = userId,
                ChangedAt = now,
                Note = "Khách hàng đã gửi yêu cầu đặt in; chờ nhân viên kiểm tra thiết kế và lập báo giá."
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            committed = true;
            return order.Id;
        }
        catch (DbUpdateException)
        {
            var existing = await db.Orders.AsNoTracking().Where(order => order.UserId == userId &&
                order.CheckoutToken == form.CheckoutToken).Select(order => (int?)order.Id).SingleOrDefaultAsync(ct);
            if (existing.HasValue) return existing.Value;
            throw;
        }
        finally
        {
            if (!committed)
            {
                foreach (var upload in uploads)
                    if (System.IO.File.Exists(upload.AbsolutePath)) System.IO.File.Delete(upload.AbsolutePath);
            }
        }
    }

    private async Task<StoredDesign> SaveDesignAsync(IFormFile file, int itemIndex, PrintSide side, CancellationToken ct)
    {
        if (file.Length is <= 0 or > MaximumFileBytes)
            throw new CheckoutValidationException("Mỗi file thiết kế phải có dung lượng từ 1 byte đến 20 MB.");

        var extension = Path.GetExtension(Path.GetFileName(file.FileName)).ToLowerInvariant();
        if (extension == ".jpeg") extension = ".jpg";
        if (extension is not (".png" or ".jpg" or ".pdf"))
            throw new CheckoutValidationException("Chỉ nhận file PNG, JPG hoặc PDF.");

        await using var source = file.OpenReadStream();
        var signature = new byte[8];
        if (source.Length < signature.Length)
            throw new CheckoutValidationException("File thiết kế không hợp lệ hoặc bị lỗi.");
        await source.ReadExactlyAsync(signature, ct);
        var valid = extension switch
        {
            ".png" => signature.AsSpan().SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" => signature.AsSpan(0, 3).SequenceEqual(new byte[] { 255, 216, 255 }),
            ".pdf" => signature.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            _ => false
        };
        if (!valid) throw new CheckoutValidationException("Nội dung file không khớp với định dạng đã chọn.");
        source.Position = 0;

        Directory.CreateDirectory(designDirectory);
        var storageKey = Guid.NewGuid().ToString("N") + extension;
        var absolutePath = Path.Combine(designDirectory, storageKey);
        try
        {
            await using (var destination = new FileStream(absolutePath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                             81920, FileOptions.Asynchronous | FileOptions.SequentialScan))
                await source.CopyToAsync(destination, ct);

            await using var saved = System.IO.File.OpenRead(absolutePath);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(saved, ct));
            return new StoredDesign(itemIndex, side, Path.GetFileName(file.FileName), storageKey,
                extension switch { ".png" => "image/png", ".jpg" => "image/jpeg", _ => "application/pdf" },
                file.Length, hash, absolutePath);
        }
        catch
        {
            if (System.IO.File.Exists(absolutePath)) System.IO.File.Delete(absolutePath);
            throw;
        }
    }

    private sealed record StoredDesign(int ItemIndex, PrintSide Side, string OriginalFileName, string StorageKey,
        string ContentType, long FileSize, string ContentHash, string AbsolutePath);
}

public sealed class CheckoutValidationException(string message) : Exception(message);

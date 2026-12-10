using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum DesignUploadStatus { Saved, Invalid, NotFound, Conflict }
public sealed record DesignUploadResult(DesignUploadStatus Status, string? Message = null);

public sealed class CartDesignService(AppDbContext db, DesignStorage storage, TimeProvider clock)
{
    public async Task<DesignUploadResult> UploadAsync(string userId, int cartItemId, PrintSide side,
        string token, IFormFile? file, CancellationToken ct)
    {
        if (cartItemId <= 0 || side is not (PrintSide.Front or PrintSide.Back) ||
            string.IsNullOrWhiteSpace(token) || file is null)
            return new(DesignUploadStatus.Invalid, "Chọn mặt in và file thiết kế hợp lệ.");
        var item = await db.CartItems.SingleOrDefaultAsync(row => row.Id == cartItemId && row.UserId == userId, ct);
        if (item is null) return new(DesignUploadStatus.NotFound);
        if (item.ConcurrencyToken != token) return new(DesignUploadStatus.Conflict);
        var sides = await db.ProductOptions.Where(option => option.Id == item.ProductOptionId)
            .Select(option => option.PrintSides).SingleOrDefaultAsync(ct);
        if (sides is < 1 or > 2 || side == PrintSide.Back && sides != 2)
            return new(DesignUploadStatus.Invalid, "Mặt in không thuộc quy cách đã chọn.");
        var current = await db.DesignFiles.Where(row => row.CartItemId == cartItemId && row.Side == side)
            .OrderByDescending(row => row.VersionNumber).ThenByDescending(row => row.Id)
            .FirstOrDefaultAsync(ct);
        var used = await db.DesignFiles.Where(row => row.CartItemId != null && row.UploadedByUserId == userId)
            .SumAsync(row => (long?)row.FileSize, ct) ?? 0;
        if (file.Length > DesignStorage.MaximumCartBytes - used + (current?.FileSize ?? 0))
            return new(DesignUploadStatus.Invalid, "Tổng file hiện hành trong giỏ không được vượt 120 MiB.");
        StoredDesignFile saved;
        try { saved = await storage.SaveAsync(file, ct); }
        catch (DesignStorageException ex) { return new(DesignUploadStatus.Invalid, ex.Message); }
        var oldKey = current?.StorageKey;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (current is null)
            {
                db.DesignFiles.Add(new DesignFile
                {
                    CartItemId = cartItemId, Side = side, VersionNumber = 1,
                    OriginalFileName = saved.OriginalFileName, StorageKey = saved.StorageKey,
                    ContentType = saved.ContentType, FileSize = saved.FileSize,
                    ContentHash = saved.ContentHash, ReviewStatus = DesignReviewStatus.Pending,
                    UploadedByUserId = userId, UploadedAt = clock.GetUtcNow().UtcDateTime,
                    CreatedAt = clock.GetUtcNow().UtcDateTime
                });
            }
            else
            {
                current.VersionNumber++;
                current.OriginalFileName = saved.OriginalFileName;
                current.StorageKey = saved.StorageKey;
                current.ContentType = saved.ContentType;
                current.FileSize = saved.FileSize;
                current.ContentHash = saved.ContentHash;
                current.UploadedAt = clock.GetUtcNow().UtcDateTime;
            }
            item.ConcurrencyToken = Guid.NewGuid().ToString("N");
            item.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            storage.Delete(saved.StorageKey);
            return new(DesignUploadStatus.Conflict, "Giỏ hàng đã thay đổi. Tải lại trước khi thử tiếp.");
        }
        catch
        {
            storage.Delete(saved.StorageKey);
            throw;
        }
        if (oldKey is not null && !await db.DesignFiles.AsNoTracking().AnyAsync(row => row.StorageKey == oldKey, ct))
            storage.Delete(oldKey);
        return new(DesignUploadStatus.Saved);
    }
}

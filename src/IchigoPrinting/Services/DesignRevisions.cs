using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum DesignReuploadOutcome { Success, NotFound, NotEligible, Conflict }

public sealed class DesignValidationException(string message) : Exception(message);

// GD5-04, BR04: khách gửi lại thiết kế sau khi Staff yêu cầu sửa. Mỗi lần gửi tạo revision mới (số cũ + 1).
// Revision cũ và file cũ được giữ nguyên. Mặt in không bị từ chối được mang sang revision mới cùng kết quả duyệt.
public sealed class DesignRevisions(AppDbContext db, DesignStorage storage, TimeProvider clock)
{
    public async Task<DesignReuploadOutcome> ReuploadAsync(string userId, int orderId,
        IReadOnlyList<DesignReuploadItem> uploads, CancellationToken ct)
    {
        var provided = uploads.Where(item => item.FrontFile is { Length: > 0 } || item.BackFile is { Length: > 0 }).ToList();
        if (provided.Count == 0) throw new DesignValidationException("Hãy chọn ít nhất một file thiết kế mới.");
        if (provided.Select(item => item.OrderItemId).Distinct().Count() != provided.Count)
            throw new DesignValidationException("Dữ liệu gửi lên không hợp lệ.");

        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId && item.UserId == userId, ct);
        if (order is null) return DesignReuploadOutcome.NotFound;
        if (order.Status != OrderStatus.RevisionRequired) return DesignReuploadOutcome.NotEligible;

        var itemIds = await db.OrderItems.Where(item => item.OrderId == orderId).Select(item => item.Id).ToListAsync(ct);
        if (provided.Any(item => !itemIds.Contains(item.OrderItemId)))
            throw new DesignValidationException("Sản phẩm không thuộc đơn hàng này.");

        var revisions = await db.OrderItemRevisions.Where(revision => itemIds.Contains(revision.OrderItemId)).ToListAsync(ct);
        var latest = revisions.GroupBy(revision => revision.OrderItemId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(revision => revision.RevisionNumber).First());
        var latestIds = latest.Values.Select(revision => revision.Id).ToList();
        var currentFiles = await db.DesignFiles
            .Where(file => file.OrderItemRevisionId.HasValue && latestIds.Contains(file.OrderItemRevisionId.Value))
            .ToListAsync(ct);

        // Kiểm tra toàn bộ trước khi ghi bất kỳ file nào.
        foreach (var upload in provided)
        {
            if (!latest.TryGetValue(upload.OrderItemId, out var previous))
                throw new DesignValidationException("Sản phẩm chưa có thiết kế để thay thế.");
            var previousFiles = currentFiles.Where(file => file.OrderItemRevisionId == previous.Id).ToList();
            var rejectedSides = previousFiles.Where(file => file.ReviewStatus == DesignReviewStatus.Rejected)
                .Select(file => file.Side).ToList();
            if (previous.ReviewStatus != DesignReviewStatus.Rejected && rejectedSides.Count == 0)
                throw new DesignValidationException($"{previous.ProductNameSnapshot} chưa có yêu cầu chỉnh sửa thiết kế.");
            if (previous.PrintSidesSnapshot == 1 && upload.BackFile is { Length: > 0 })
                throw new DesignValidationException($"{previous.ProductNameSnapshot} chỉ in một mặt.");
            if (rejectedSides.Contains(PrintSide.Front) && upload.FrontFile is not { Length: > 0 })
                throw new DesignValidationException($"Vui lòng chọn file mặt trước mới cho {previous.ProductNameSnapshot}.");
            if (rejectedSides.Contains(PrintSide.Back) && upload.BackFile is not { Length: > 0 })
                throw new DesignValidationException($"Vui lòng chọn file mặt sau mới cho {previous.ProductNameSnapshot}.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var newKeys = new List<string>();
        var committed = false;
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            foreach (var upload in provided)
            {
                var previous = latest[upload.OrderItemId];
                var previousFiles = currentFiles.Where(file => file.OrderItemRevisionId == previous.Id).ToList();
                var revision = new OrderItemRevision
                {
                    OrderItemId = previous.OrderItemId, ProductId = previous.ProductId,
                    ProductOptionId = previous.ProductOptionId, RevisionNumber = previous.RevisionNumber + 1,
                    ProductNameSnapshot = previous.ProductNameSnapshot, SizeSnapshot = previous.SizeSnapshot,
                    MaterialSnapshot = previous.MaterialSnapshot, PrintSidesSnapshot = previous.PrintSidesSnapshot,
                    ReferenceUnitPriceSnapshot = previous.ReferenceUnitPriceSnapshot, Quantity = previous.Quantity,
                    CustomerNote = previous.CustomerNote, ReviewStatus = DesignReviewStatus.Pending,
                    CreatedByUserId = userId, CreatedAt = now
                };
                db.OrderItemRevisions.Add(revision);
                await db.SaveChangesAsync(ct);

                foreach (var side in new[] { PrintSide.Front, PrintSide.Back })
                {
                    var file = side == PrintSide.Front ? upload.FrontFile : upload.BackFile;
                    var old = previousFiles.SingleOrDefault(entry => entry.Side == side);
                    if (file is { Length: > 0 })
                    {
                        StoredDesignFile saved;
                        try { saved = await storage.SaveAsync(file, ct); }
                        catch (DesignStorageException ex) { throw new DesignValidationException(ex.Message); }
                        newKeys.Add(saved.StorageKey);
                        db.DesignFiles.Add(new DesignFile
                        {
                            OrderItemRevisionId = revision.Id, Side = side, VersionNumber = (old?.VersionNumber ?? 0) + 1,
                            OriginalFileName = saved.OriginalFileName, StorageKey = saved.StorageKey,
                            ContentType = saved.ContentType, FileSize = saved.FileSize, ContentHash = saved.ContentHash,
                            ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = userId,
                            UploadedAt = now, CreatedAt = now
                        });
                    }
                    else if (old is not null)
                    {
                        // Mặt không bị từ chối giữ nguyên file và kết quả duyệt.
                        db.DesignFiles.Add(new DesignFile
                        {
                            OrderItemRevisionId = revision.Id, Side = side, VersionNumber = old.VersionNumber,
                            OriginalFileName = old.OriginalFileName, StorageKey = old.StorageKey,
                            ContentType = old.ContentType, FileSize = old.FileSize, ContentHash = old.ContentHash,
                            ReviewStatus = old.ReviewStatus, UploadedByUserId = old.UploadedByUserId,
                            ReviewedByUserId = old.ReviewedByUserId, UploadedAt = old.UploadedAt,
                            ReviewedAt = old.ReviewedAt, CreatedAt = now
                        });
                    }
                }
            }

            // Revision mới làm mất hiệu lực báo giá dựa trên revision cũ (DATABASE_DESIGN 4.3.4).
            var quotes = await db.Quotes.Where(quote => quote.OrderId == orderId &&
                (quote.Status == QuoteStatus.Draft || quote.Status == QuoteStatus.Sent || quote.Status == QuoteStatus.Accepted))
                .ToListAsync(ct);
            foreach (var quote in quotes)
            {
                quote.Status = QuoteStatus.Superseded;
                quote.SupersededAt = now;
            }

            order.Status = OrderStatus.PendingReview;
            order.UpdatedAt = now;
            order.ConcurrencyToken = Guid.NewGuid().ToString("N");
            db.OrderStatusHistory.Add(new OrderStatusHistory
            {
                OrderId = order.Id, PreviousStatus = OrderStatus.RevisionRequired, NewStatus = OrderStatus.PendingReview,
                ChangedByUserId = userId, ChangedAt = now,
                Note = "Khách hàng đã gửi phiên bản thiết kế mới, chờ nhân viên kiểm tra lại."
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            committed = true;
            return DesignReuploadOutcome.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return DesignReuploadOutcome.Conflict;
        }
        finally
        {
            if (!committed)
                foreach (var key in newKeys) storage.Delete(key);
        }
    }
}

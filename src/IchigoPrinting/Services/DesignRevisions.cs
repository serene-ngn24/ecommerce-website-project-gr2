using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum DesignReuploadOutcome { Success, NotFound, NotEligible, Conflict }
public enum DesignReviewOutcome
{
    Success, NotAuthorized, NotFound, NotRequired, NotLatestRevision, NotEligible, Conflict
}

public sealed class DesignValidationException(string message) : Exception(message);

// GD5-04, BR04: khách gửi lại thiết kế sau khi Staff yêu cầu sửa. Mỗi lần gửi tạo revision mới (số cũ + 1).
// Revision cũ và file cũ được giữ nguyên; mọi mặt của revision mới cần được review độc lập.
public sealed class DesignRevisions(AppDbContext db, DesignStorage storage, TimeProvider clock)
{
    public async Task<DesignReviewOutcome> ReviewFileAsync(string reviewerUserId, int orderId,
        int designFileId, bool approve, string? rejectionReason, CancellationToken ct)
    {
        var normalizedReason = rejectionReason?.Trim();
        if (!approve && string.IsNullOrWhiteSpace(normalizedReason))
            throw new DesignValidationException("Vui lòng nhập lý do từ chối thiết kế.");
        if (string.IsNullOrWhiteSpace(reviewerUserId))
            throw new DesignValidationException("Không xác định được nhân viên kiểm duyệt.");
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var isReviewStaff = await (from userRole in db.UserRoles
                join role in db.Roles on userRole.RoleId equals role.Id
                where userRole.UserId == reviewerUserId &&
                      (role.NormalizedName == "STAFF" || role.NormalizedName == "ADMIN")
                select userRole.UserId).AnyAsync(ct);
            if (!isReviewStaff) return DesignReviewOutcome.NotAuthorized;

            var target = await (from file in db.DesignFiles
                join revision in db.OrderItemRevisions on file.OrderItemRevisionId equals revision.Id
                join item in db.OrderItems on revision.OrderItemId equals item.Id
                join order in db.Orders on item.OrderId equals order.Id
                where file.Id == designFileId && order.Id == orderId
                select new { File = file, Revision = revision, Item = item, Order = order })
                .SingleOrDefaultAsync(ct);
            if (target is null) return DesignReviewOutcome.NotFound;
            if (target.Order.Status != OrderStatus.PendingReview)
                return DesignReviewOutcome.NotEligible;

            var latestRevisionNumber = await db.OrderItemRevisions
                .Where(revision => revision.OrderItemId == target.Item.Id)
                .MaxAsync(revision => (int?)revision.RevisionNumber, ct);
            if (latestRevisionNumber is null || latestRevisionNumber != target.Revision.RevisionNumber)
                return DesignReviewOutcome.NotLatestRevision;

            var requiredSides = target.Revision.PrintSidesSnapshot == 2
                ? new[] { PrintSide.Front, PrintSide.Back }
                : new[] { PrintSide.Front };
            if (!requiredSides.Contains(target.File.Side)) return DesignReviewOutcome.NotRequired;
            if (target.File.ReviewStatus != DesignReviewStatus.Pending)
                return DesignReviewOutcome.NotEligible;

            var now = clock.GetUtcNow().UtcDateTime;
            target.File.ReviewStatus = approve ? DesignReviewStatus.Approved : DesignReviewStatus.Rejected;
            target.File.ReviewedByUserId = reviewerUserId;
            target.File.ReviewedAt = now;
            target.File.RejectionReason = approve ? null : normalizedReason;

            var requiredFiles = await db.DesignFiles
                .Where(file => file.OrderItemRevisionId == target.Revision.Id && requiredSides.Contains(file.Side))
                .ToListAsync(ct);
            var rejectedFile = requiredFiles.Where(file => file.ReviewStatus == DesignReviewStatus.Rejected)
                .OrderByDescending(file => file.ReviewedAt).FirstOrDefault();
            if (rejectedFile is not null)
            {
                target.Revision.ReviewStatus = DesignReviewStatus.Rejected;
                target.Revision.ReviewedByUserId = rejectedFile.ReviewedByUserId;
                target.Revision.ReviewedAt = rejectedFile.ReviewedAt;
                target.Revision.RejectionReason = rejectedFile.RejectionReason;
            }
            else if (requiredSides.All(side => requiredFiles.Any(file => file.Side == side &&
                         file.ReviewStatus == DesignReviewStatus.Approved)))
            {
                target.Revision.ReviewStatus = DesignReviewStatus.Approved;
                target.Revision.ReviewedByUserId = reviewerUserId;
                target.Revision.ReviewedAt = now;
                target.Revision.RejectionReason = null;
            }
            else if (target.Revision.ReviewStatus != DesignReviewStatus.Rejected)
            {
                target.Revision.ReviewStatus = DesignReviewStatus.Pending;
                target.Revision.ReviewedByUserId = null;
                target.Revision.ReviewedAt = null;
                target.Revision.RejectionReason = null;
            }

            var previousOrderStatus = target.Order.Status;
            if (!approve)
            {
                target.Order.Status = OrderStatus.RevisionRequired;
                db.OrderStatusHistory.Add(new OrderStatusHistory
                {
                    OrderId = target.Order.Id, PreviousStatus = previousOrderStatus,
                    NewStatus = target.Order.Status, ChangedByUserId = reviewerUserId,
                    ChangedAt = now, Note = $"Thiết kế bị từ chối: {normalizedReason}"
                });
            }

            // The order token serializes review with customer reupload and quote updates.
            target.Order.ConcurrencyToken = Guid.NewGuid().ToString("N");
            target.Order.UpdatedAt = now;
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return DesignReviewOutcome.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return DesignReviewOutcome.Conflict;
        }
        catch (DbUpdateException ex) when (IsSqliteLockConflict(ex.InnerException))
        {
            return DesignReviewOutcome.Conflict;
        }
        catch (SqliteException ex) when (IsSqliteLockConflict(ex))
        {
            return DesignReviewOutcome.Conflict;
        }
    }

    private static bool IsSqliteLockConflict(Exception? exception) =>
        exception is SqliteException { SqliteErrorCode: 5 or 6 };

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
                            OrderItemRevisionId = revision.Id, Side = side, VersionNumber = revision.RevisionNumber,
                            OriginalFileName = saved.OriginalFileName, StorageKey = saved.StorageKey,
                            ContentType = saved.ContentType, FileSize = saved.FileSize, ContentHash = saved.ContentHash,
                            ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = userId,
                            UploadedAt = now, CreatedAt = now
                        });
                    }
                    else if (old is not null)
                    {
                        // Tái sử dụng file vật lý, nhưng kết quả review thuộc revision cũ không được kế thừa.
                        db.DesignFiles.Add(new DesignFile
                        {
                            OrderItemRevisionId = revision.Id, Side = side, VersionNumber = revision.RevisionNumber,
                            OriginalFileName = old.OriginalFileName, StorageKey = old.StorageKey,
                            ContentType = old.ContentType, FileSize = old.FileSize, ContentHash = old.ContentHash,
                            ReviewStatus = DesignReviewStatus.Pending, UploadedByUserId = old.UploadedByUserId,
                            UploadedAt = old.UploadedAt, CreatedAt = now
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
        catch (DbUpdateException ex) when (IsSqliteLockConflict(ex.InnerException))
        {
            return DesignReuploadOutcome.Conflict;
        }
        catch (SqliteException ex) when (IsSqliteLockConflict(ex))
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

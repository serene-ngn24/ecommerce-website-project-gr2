using IchigoPrinting.Areas.Staff.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed class StaffOrderQueries(AppDbContext db)
{
    public const int PageSize = 20;

    public async Task<StaffOrderPage> GetPageAsync(OrderStatus? status, int page, CancellationToken ct, bool needsAction = false)
    {
        page = Math.Max(page, 1);
        var orders = db.Orders.AsNoTracking();
        if (status is { } selected) orders = orders.Where(order => order.Status == selected);
        if (needsAction) orders = orders.Where(order => StaffWorkflow.NeedsStaff.Contains(order.Status));

        var total = await orders.CountAsync(ct);
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Min(page, pageCount);
        var rows = await orders.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(order => new
            {
                order.Id, order.OrderCode, order.CreatedAt, order.Status,
                CustomerName = db.Users.Where(user => user.Id == order.UserId)
                    .Select(user => user.FullName ?? user.Email ?? "Khách hàng").FirstOrDefault() ?? "Khách hàng",
                Quote = db.Quotes.Where(quote => quote.OrderId == order.Id)
                    .OrderByDescending(quote => quote.VersionNumber)
                    .Select(quote => new { quote.VersionNumber, quote.Status, quote.TotalAmount }).FirstOrDefault()
            }).ToListAsync(ct);

        return new StaffOrderPage(rows.Select(row => new StaffOrderRow(row.Id, row.OrderCode,
            row.CustomerName, row.CreatedAt, StatusLabel(row.Status), row.Quote?.VersionNumber,
            row.Quote is null ? null : QuoteStatusLabel(row.Quote.Status), row.Quote?.TotalAmount,
            StaffWorkflow.NextAction(row.Status), StaffWorkflow.NeedsStaff.Contains(row.Status))).ToList(),
            status?.ToString(), page, pageCount, total, needsAction);
    }

    public async Task<StaffOrderDetails?> GetDetailsAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().Where(item => item.Id == orderId)
            .Select(item => new
            {
                item.Id, item.OrderCode, item.UserId, item.CreatedAt, item.UpdatedAt, item.Status,
                item.RecipientName, item.PhoneNumber, item.Email, item.ProvinceOrCity, item.Ward,
                item.AddressLine, item.CustomerNote, item.RequestedVoucherCode, item.TrackingNumber, item.EstimatedDeliveryAt
            }).SingleOrDefaultAsync(ct);
        if (order is null) return null;

        var customer = await db.Users.AsNoTracking().Where(user => user.Id == order.UserId)
            .Select(user => user.FullName ?? user.Email ?? "Khách hàng").SingleOrDefaultAsync(ct) ?? "Khách hàng";
        var itemIds = await db.OrderItems.AsNoTracking().Where(item => item.OrderId == orderId)
            .OrderBy(item => item.Id).Select(item => item.Id).ToListAsync(ct);
        var revisions = await db.OrderItemRevisions.AsNoTracking().Where(revision => itemIds.Contains(revision.OrderItemId))
            .OrderBy(revision => revision.OrderItemId).ThenByDescending(revision => revision.RevisionNumber)
            .Select(revision => new
            {
                revision.Id, revision.OrderItemId, revision.RevisionNumber, revision.ProductNameSnapshot,
                revision.SizeSnapshot, revision.MaterialSnapshot, revision.PrintSidesSnapshot,
                revision.ReferenceUnitPriceSnapshot, revision.Quantity, revision.CustomerNote,
                revision.ReviewStatus, revision.RejectionReason, revision.ReviewedByUserId, revision.ReviewedAt
            }).ToListAsync(ct);
        var revisionIds = revisions.Select(revision => revision.Id).ToArray();
        var latestRevisionIds = revisions.GroupBy(revision => revision.OrderItemId)
            .ToDictionary(group => group.Key, group => group.Max(revision => revision.RevisionNumber));
        var files = await db.DesignFiles.AsNoTracking().Where(file => file.OrderItemRevisionId != null &&
                revisionIds.Contains(file.OrderItemRevisionId.Value))
            .OrderBy(file => file.Id)
            .Select(file => new
            {
                file.Id, RevisionId = file.OrderItemRevisionId!.Value, file.OriginalFileName,
                file.Side, file.VersionNumber, file.FileSize, file.ReviewStatus,
                file.RejectionReason, file.UploadedAt
            }).ToListAsync(ct);
        var reviewerIds = revisions.Where(revision => revision.ReviewedByUserId != null)
            .Select(revision => revision.ReviewedByUserId!).Distinct().ToArray();
        var reviewers = await db.Users.AsNoTracking().Where(user => reviewerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName ?? user.Email ?? "Nhân viên", ct);
        var itemViews = itemIds.Select(itemId => new StaffOrderItem(itemId,
            revisions.Where(revision => revision.OrderItemId == itemId).Select(revision =>
                new StaffOrderRevision(revision.Id, revision.RevisionNumber,
                    latestRevisionIds[revision.OrderItemId] == revision.RevisionNumber, revision.ProductNameSnapshot,
                    revision.SizeSnapshot, revision.MaterialSnapshot, revision.PrintSidesSnapshot,
                    revision.ReferenceUnitPriceSnapshot, revision.Quantity, revision.CustomerNote,
                    DesignStatusLabel(revision.ReviewStatus), revision.RejectionReason,
                    revision.ReviewedByUserId is { } reviewerId && reviewers.TryGetValue(reviewerId, out var reviewer) ? reviewer : null,
                    revision.ReviewedAt,
                    files.Where(file => file.RevisionId == revision.Id).Select(file => new StaffDesignFile(
                        file.Id, file.OriginalFileName, file.Side == PrintSide.Front ? "Mặt trước" : "Mặt sau",
                        file.VersionNumber, file.FileSize, DesignStatusLabel(file.ReviewStatus),
                        order.Status == OrderStatus.PendingReview &&
                        latestRevisionIds[revision.OrderItemId] == revision.RevisionNumber &&
                        file.ReviewStatus == DesignReviewStatus.Pending &&
                        (file.Side == PrintSide.Front || revision.PrintSidesSnapshot == 2 && file.Side == PrintSide.Back),
                        file.RejectionReason, file.UploadedAt)).ToList())).ToList())).ToList();

        var historyRows = await (from history in db.OrderStatusHistory.AsNoTracking()
                                 where history.OrderId == orderId
                                 join user in db.Users.AsNoTracking() on history.ChangedByUserId equals user.Id into actors
                                 from actor in actors.DefaultIfEmpty()
                                 orderby history.ChangedAt, history.Id
                                 select new
                                 {
                                     history.PreviousStatus, history.NewStatus, history.ChangedAt, history.Note,
                                     Actor = actor == null ? null : actor.FullName ?? actor.Email
                                 }).ToListAsync(ct);
        var quoteRows = await db.Quotes.AsNoTracking().Where(quote => quote.OrderId == orderId)
            .OrderByDescending(quote => quote.VersionNumber)
            .Select(quote => new
            {
                quote.VersionNumber, quote.Status, quote.Subtotal, quote.DiscountAmount,
                quote.ShippingFeeAmount, quote.TotalAmount, quote.CreatedAt, quote.SentAt, quote.AcceptedAt,
                quote.ImportFeeAmount, quote.VatRatePercent,
                quote.InternationalShippingAmount, quote.ImportDutyAmount, quote.ImportDutyNote
            }).ToListAsync(ct);

        return new StaffOrderDetails(order.Id, order.OrderCode, customer, order.CreatedAt, order.UpdatedAt,
            StatusLabel(order.Status), order.Status == OrderStatus.PendingReview, order.RecipientName, order.PhoneNumber, order.Email,
            string.Join(", ", new[] { order.AddressLine, order.Ward, order.ProvinceOrCity }
                .Where(value => !string.IsNullOrWhiteSpace(value))), order.CustomerNote,
            order.RequestedVoucherCode, itemViews,
            historyRows.Select(row => new StaffOrderHistory(row.PreviousStatus is { } previous ? StatusLabel(previous) : null,
                StatusLabel(row.NewStatus), row.Actor, row.ChangedAt, row.Note)).ToList(),
            quoteRows.Select(quote => new StaffQuoteSummary(quote.VersionNumber, QuoteStatusLabel(quote.Status),
                quote.Subtotal, quote.DiscountAmount, quote.ShippingFeeAmount, quote.TotalAmount,
                quote.CreatedAt, quote.SentAt, quote.AcceptedAt) { ImportFeeAmount = quote.ImportFeeAmount, VatRatePercent = quote.VatRatePercent,
                    InternationalShippingAmount = quote.InternationalShippingAmount, ImportDutyAmount = quote.ImportDutyAmount,
                    ImportDutyNote = quote.ImportDutyNote }).ToList())
        { TrackingNumber = order.TrackingNumber, EstimatedDeliveryAt = order.EstimatedDeliveryAt };
    }

    public static string StatusLabel(OrderStatus status) => OrderStatusText.Label(status);

    private static string QuoteStatusLabel(QuoteStatus status) => status switch
    {
        QuoteStatus.Draft => "Bản nháp", QuoteStatus.Sent => "Đã gửi",
        QuoteStatus.Accepted => "Đã chấp nhận", QuoteStatus.Rejected => "Đã từ chối",
        QuoteStatus.Superseded => "Đã thay thế", QuoteStatus.Expired => "Hết hạn",
        _ => status.ToString()
    };

    private static string DesignStatusLabel(DesignReviewStatus status) => status switch
    {
        DesignReviewStatus.Pending => "Chờ duyệt", DesignReviewStatus.Approved => "Đã duyệt",
        DesignReviewStatus.Rejected => "Bị từ chối", _ => status.ToString()
    };
}

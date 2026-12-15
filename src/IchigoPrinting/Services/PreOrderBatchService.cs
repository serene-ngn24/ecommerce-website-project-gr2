using System.Globalization;
using System.Text;
using IchigoPrinting.Areas.Staff.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed record BatchResult(bool Success, string Message, byte[]? Csv = null, string? FileName = null);

public sealed class PreOrderBatchService(AppDbContext db, TimeProvider clock)
{
    private static BatchResult Fail(string message) => new(false, message);
    private static BatchResult Ok(string message) => new(true, message);
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static bool Accepting(PreOrderBatch batch, DateTime now) =>
        batch.Status == BatchStatus.Open && batch.OpenAt <= now && now < batch.CloseAt;

    public Task<List<BatchListRow>> ListAsync(CancellationToken ct) => db.PreOrderBatches.AsNoTracking()
        .OrderByDescending(b => b.OpenAt).ThenByDescending(b => b.Id)
        .Select(b => new BatchListRow(b, db.PreOrderBatchItems.Count(m => m.PreOrderBatchId == b.Id && m.RemovedAt == null)))
        .ToListAsync(ct);

    // Read-only eligibility evaluation. For writes this is always called inside the same transaction.
    private async Task<BatchOrderRow> EvaluateAsync(Order order, int? pinnedQuote, bool member, CancellationToken ct)
    {
        var quote = await db.Quotes.AsNoTracking().Where(q => q.OrderId == order.Id &&
            (pinnedQuote == null || q.Id == pinnedQuote))
            .OrderByDescending(q => q.VersionNumber).FirstOrDefaultAsync(ct);
        var items = await db.OrderItems.AsNoTracking().Where(i => i.OrderId == order.Id).Select(i => i.Id).ToListAsync(ct);
        var revisions = await db.OrderItemRevisions.AsNoTracking().Where(r => items.Contains(r.OrderItemId))
            .OrderByDescending(r => r.RevisionNumber).ToListAsync(ct);
        var latest = revisions.GroupBy(r => r.OrderItemId).ToDictionary(g => g.Key, g => g.First());
        var revisionIds = latest.Values.Select(r => r.Id).ToArray();
        var files = await db.DesignFiles.AsNoTracking().Where(f => f.OrderItemRevisionId.HasValue &&
            revisionIds.Contains(f.OrderItemRevisionId.Value) && f.ReviewStatus == DesignReviewStatus.Approved).ToListAsync(ct);
        bool HasSide(int id, PrintSide side) => files.Any(f => f.OrderItemRevisionId == id && f.Side == side);
        var design = items.Count > 0 && latest.Count == items.Count && latest.Values.All(r =>
            r.ReviewStatus == DesignReviewStatus.Approved && HasSide(r.Id, PrintSide.Front) &&
            (r.PrintSidesSnapshot != 2 || HasSide(r.Id, PrintSide.Back)));
        var lines = quote is null ? new List<QuoteItem>() : await db.QuoteItems.AsNoTracking()
            .Where(l => l.QuoteId == quote.Id && l.OrderId == order.Id).ToListAsync(ct);
        var accepted = quote is not null && quote.Status == QuoteStatus.Accepted && quote.AcceptedAt != null &&
            quote.TotalAmount > 0 && lines.Count == items.Count && items.Count > 0 &&
            lines.Select(l => l.OrderItemId).Distinct().Count() == items.Count &&
            lines.All(l => latest.TryGetValue(l.OrderItemId, out var r) && l.OrderItemRevisionId == r.Id &&
                (decimal)l.UnitPrice * r.Quantity == l.LineTotal) &&
            lines.Sum(l => (decimal)l.LineTotal) == quote.Subtotal &&
            (decimal)quote.Subtotal - quote.DiscountAmount + quote.ImportFeeAmount + quote.ShippingFeeAmount == quote.TotalAmount;
        var paid = false;
        if (quote is not null)
        {
            paid = !await db.Payments.AnyAsync(p => p.QuoteId == quote.Id && p.ReconciliationStatus == ReconciliationStatus.Required, ct)
                && await db.Payments.AnyAsync(p => p.QuoteId == quote.Id && p.Status == PaymentStatus.Succeeded &&
                    p.Amount == quote.TotalAmount && p.ReceivedAmount == p.Amount && p.Currency == "VND" &&
                    p.ReceivedCurrency == p.Currency && p.VerifiedAt != null && p.ReconciliationStatus != ReconciliationStatus.Required, ct);
        }
        var reasons = new List<string>();
        if (!design) reasons.Add("Thiết kế mới nhất chưa được duyệt đủ mặt in");
        if (!accepted) reasons.Add("Báo giá chưa xác nhận hoặc không khớp revision hiện hành");
        if (!paid) reasons.Add("Chưa thanh toán hợp lệ hoặc cần đối soát");
        var valid = design && accepted && paid;
        if (order.Status != (member ? OrderStatus.Batched : OrderStatus.Paid))
            reasons.Add(member ? "Đơn không ở trạng thái đã gom" : "Đơn không ở trạng thái đã thanh toán");
        return new(order.Id, order.OrderCode, order.Status, quote?.Id, design, accepted, paid,
            !member && valid && order.Status == OrderStatus.Paid,
            reasons.Count == 0 ? "Đủ điều kiện" : string.Join("; ", reasons), member,
            member && valid && order.Status == OrderStatus.Batched);
    }

    public async Task<BatchDetails?> DetailsAsync(int id, CancellationToken ct)
    {
        var batch = await db.PreOrderBatches.AsNoTracking().SingleOrDefaultAsync(b => b.Id == id, ct);
        if (batch is null) return null;
        var active = await db.PreOrderBatchItems.AsNoTracking().Where(m => m.RemovedAt == null).ToListAsync(ct);
        var memberships = active.Where(m => m.PreOrderBatchId == id).ToDictionary(m => m.OrderId);
        var occupied = active.Select(m => m.OrderId).ToHashSet();
        var memberIds = memberships.Keys.ToArray();
        var orders = await db.Orders.AsNoTracking().Where(o => memberIds.Contains(o.Id) ||
            o.Status == OrderStatus.PendingReview || o.Status == OrderStatus.RevisionRequired ||
            o.Status == OrderStatus.AwaitingQuoteConfirmation || o.Status == OrderStatus.AwaitingPayment ||
            o.Status == OrderStatus.Paid || o.Status == OrderStatus.OnHold).OrderByDescending(o => o.Id).ToListAsync(ct);
        var candidates = new List<BatchOrderRow>(); var members = new List<BatchOrderRow>();
        foreach (var order in orders)
        {
            if (memberships.TryGetValue(order.Id, out var m)) members.Add(await EvaluateAsync(order, m.QuoteId, true, ct));
            else if (batch.Status == BatchStatus.Open && !occupied.Contains(order.Id)) candidates.Add(await EvaluateAsync(order, null, false, ct));
        }
        return new(batch, Accepting(batch, Now), candidates, members);
    }

    private static void Touch(PreOrderBatch batch, DateTime now)
    { batch.UpdatedAt = now; batch.ConcurrencyToken = Guid.NewGuid().ToString("N"); }
    private void Transition(Order order, OrderStatus next, string actor, DateTime now, string note)
    {
        var previous = order.Status;
        order.Status = next; order.UpdatedAt = now; order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, PreviousStatus = previous,
            NewStatus = next, ChangedByUserId = actor, ChangedAt = now, Note = note });
    }
    private static bool IsConflict(Exception e)
    {
        for (Exception? x = e; x != null; x = x.InnerException)
            if (x is DbUpdateConcurrencyException || x is SqliteException { SqliteErrorCode: 5 or 6 or 19 }) return true;
        return false;
    }
    private async Task<BatchResult> WriteAsync(int id, string token, Func<PreOrderBatch, Task<BatchResult>> work, CancellationToken ct)
    {
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var batch = await db.PreOrderBatches.SingleOrDefaultAsync(b => b.Id == id, ct);
            if (batch is null) return Fail("Không tìm thấy đợt.");
            if (batch.ConcurrencyToken != token) return Fail("Dữ liệu đợt đã thay đổi. Vui lòng tải lại và thử lại.");
            var result = await work(batch);
            if (!result.Success) return result;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (Exception e) when (IsConflict(e)) { return Fail("Dữ liệu xung đột hoặc đang được cập nhật. Vui lòng tải lại."); }
    }

    public Task<BatchResult> AddAsync(int id, string token, int[] orderIds, string actor, CancellationToken ct) =>
        WriteAsync(id, token, async batch =>
        {
            var now = Now;
            if (!Accepting(batch, now)) return Fail("Đợt không đang mở hoặc ngoài thời gian nhận đơn.");
            var ids = orderIds.Distinct().ToArray();
            if (ids.Length == 0 || ids.Length > 100 || ids.Any(i => i <= 0)) return Fail("Chọn từ 1 đến 100 đơn hợp lệ.");
            if (await db.PreOrderBatchItems.AnyAsync(m => ids.Contains(m.OrderId) && m.RemovedAt == null, ct))
                return Fail("Có đơn đã thuộc một đợt. Không gom trùng.");
            var orders = await db.Orders.Where(o => ids.Contains(o.Id)).ToListAsync(ct);
            if (orders.Count != ids.Length) return Fail("Có đơn không tồn tại.");
            var checkedRows = new List<BatchOrderRow>();
            foreach (var order in orders)
            {
                var row = await EvaluateAsync(order, null, false, ct);
                if (!row.CanAdd || row.QuoteId == null) return Fail($"{row.Code}: {row.Reason}. Không đơn nào được thêm.");
                checkedRows.Add(row);
            }
            if (!Accepting(batch, Now)) return Fail("Đợt đã hết thời gian nhận đơn.");
            foreach (var order in orders)
            {
                var row = checkedRows.Single(r => r.Id == order.Id);
                db.PreOrderBatchItems.Add(new PreOrderBatchItem { PreOrderBatchId = id, OrderId = order.Id,
                    QuoteId = row.QuoteId!.Value, AddedAt = now, AddedByUserId = actor });
                Transition(order, OrderStatus.Batched, actor, now, $"Đã gom vào đợt {batch.BatchCode}.");
            }
            Touch(batch, now);
            return Ok($"Đã gom {orders.Count} đơn vào đợt.");
        }, ct);

    public Task<BatchResult> RemoveAsync(int id, string token, int orderId, string? reason, string actor, CancellationToken ct) =>
        WriteAsync(id, token, async batch =>
        {
            if (batch.Status != BatchStatus.Open) return Fail("Chỉ được gỡ đơn khỏi đợt đang mở.");
            reason = reason?.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500) return Fail("Nhập lý do gỡ (tối đa 500 ký tự).");
            var member = await db.PreOrderBatchItems.SingleOrDefaultAsync(m => m.PreOrderBatchId == id && m.OrderId == orderId && m.RemovedAt == null, ct);
            var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == orderId, ct);
            if (member is null || order is null) return Fail("Không tìm thấy thành viên đang hiệu lực.");
            if (order.Status is OrderStatus.InProduction or OrderStatus.InTransitToVietnam or OrderStatus.ArrivedAtWarehouse
                or OrderStatus.ReadyForPickup or OrderStatus.Shipping or OrderStatus.Completed)
                return Fail("Đơn đã vào sản xuất hoặc giao hàng, không thể gỡ trực tiếp.");
            var now = Now;
            var row = await EvaluateAsync(order, member.QuoteId, true, ct);
            member.RemovedAt = now; member.RemovedByUserId = actor; member.RemovedReason = reason;
            if (order.Status == OrderStatus.Batched)
            {
                var next = row.MemberValid ? OrderStatus.Paid : OrderStatus.OnHold;
                if (next == OrderStatus.OnHold) order.HoldReason = $"Gỡ đợt {batch.BatchCode}: {reason}";
                Transition(order, next, actor, now, $"Gỡ khỏi đợt {batch.BatchCode}: {reason}");
            }
            Touch(batch, now);
            return Ok("Đã gỡ đơn và lưu lịch sử.");
        }, ct);

    // F26: create a batch (open now or keep as draft) and open a draft later.
    public async Task<BatchResult> CreateAsync(string? code, string? name, string? description, DateTime? openAt,
        DateTime? closeAt, bool openNow, string actor, CancellationToken ct)
    {
        code = code?.Trim().ToUpperInvariant();
        name = name?.Trim();
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (string.IsNullOrEmpty(code) || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{3,32}$"))
            return Fail("Mã đợt gồm 3 đến 32 ký tự: chữ in hoa, số hoặc dấu gạch nối (ví dụ PO-202701).");
        if (string.IsNullOrEmpty(name) || name.Length > 200) return Fail("Nhập tên đợt (tối đa 200 ký tự).");
        if (description?.Length > 1000) return Fail("Mô tả tối đa 1000 ký tự.");
        if (openAt is null || closeAt is null) return Fail("Chọn thời gian mở và hạn nhận đơn.");
        // The form sends Vietnam local time.
        var open = DateTime.SpecifyKind(openAt.Value.AddHours(-7), DateTimeKind.Utc);
        var close = DateTime.SpecifyKind(closeAt.Value.AddHours(-7), DateTimeKind.Utc);
        if (close <= open) return Fail("Hạn nhận đơn phải sau thời gian mở.");
        if (close <= Now) return Fail("Hạn nhận đơn phải ở tương lai.");
        if (await db.PreOrderBatches.AnyAsync(b => b.BatchCode == code, ct)) return Fail($"Mã đợt {code} đã tồn tại.");
        db.PreOrderBatches.Add(new PreOrderBatch
        {
            BatchCode = code, Name = name, Description = description, OpenAt = open, CloseAt = close,
            Status = openNow ? BatchStatus.Open : BatchStatus.Draft, CreatedAt = Now, CreatedByUserId = actor
        });
        try { await db.SaveChangesAsync(ct); }
        catch (Exception e) when (IsConflict(e) || e is DbUpdateException) { return Fail("Không tạo được đợt, mã đợt có thể đã tồn tại."); }
        return Ok(openNow ? $"Đã tạo và mở đợt {code}." : $"Đã tạo đợt {code} ở dạng nháp.");
    }

    public Task<BatchResult> OpenAsync(int id, string token, CancellationToken ct) =>
        WriteAsync(id, token, batch =>
        {
            if (batch.Status != BatchStatus.Draft) return Task.FromResult(Fail("Chỉ mở được đợt đang ở dạng nháp."));
            if (batch.CloseAt <= Now) return Task.FromResult(Fail("Hạn nhận đơn của đợt đã qua."));
            batch.Status = BatchStatus.Open;
            Touch(batch, Now);
            return Task.FromResult(Ok($"Đã mở đợt {batch.BatchCode}."));
        }, ct);

    // GD7-03: edit the name, description and deadline of a batch that is not closed yet.
    public Task<BatchResult> UpdateAsync(int id, string token, string? name, string? description, DateTime? closeAt, CancellationToken ct) =>
        WriteAsync(id, token, batch =>
        {
            name = name?.Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (batch.Status is not (BatchStatus.Draft or BatchStatus.Open)) return Task.FromResult(Fail("Chỉ sửa được đợt nháp hoặc đang mở."));
            if (string.IsNullOrEmpty(name) || name.Length > 200) return Task.FromResult(Fail("Nhập tên đợt (tối đa 200 ký tự)."));
            if (description?.Length > 1000) return Task.FromResult(Fail("Mô tả tối đa 1000 ký tự."));
            if (closeAt is null) return Task.FromResult(Fail("Chọn hạn nhận đơn."));
            var close = DateTime.SpecifyKind(closeAt.Value.AddHours(-7), DateTimeKind.Utc);
            if (close <= batch.OpenAt || close <= Now) return Task.FromResult(Fail("Hạn nhận đơn phải ở tương lai và sau thời gian mở."));
            batch.Name = name; batch.Description = description; batch.CloseAt = close;
            Touch(batch, Now);
            return Task.FromResult(Ok($"Đã cập nhật đợt {batch.BatchCode}."));
        }, ct);

    // GD7-03: cancel a batch created by mistake. Only an empty batch can be cancelled, so no paid order is left
    // pointing at a cancelled batch; staff remove orders first. The row is kept for history, never deleted.
    public Task<BatchResult> CancelAsync(int id, string token, CancellationToken ct) =>
        WriteAsync(id, token, async batch =>
        {
            if (batch.Status is not (BatchStatus.Draft or BatchStatus.Open)) return Fail("Chỉ hủy được đợt nháp hoặc đang mở.");
            if (await db.PreOrderBatchItems.AnyAsync(m => m.PreOrderBatchId == id && m.RemovedAt == null, ct))
                return Fail("Đợt còn đơn. Gỡ các đơn khỏi đợt trước khi hủy.");
            batch.Status = BatchStatus.Cancelled;
            Touch(batch, Now);
            return Ok($"Đã hủy đợt {batch.BatchCode}.");
        }, ct);

    public Task<BatchResult> CloseAsync(int id, string token, string actor, CancellationToken ct) =>
        WriteAsync(id, token, async batch =>
        {
            var now = Now;
            if (batch.Status != BatchStatus.Open || now < batch.OpenAt) return Fail("Chỉ đóng đợt đã mở.");
            var members = await db.PreOrderBatchItems.AsNoTracking().Where(m => m.PreOrderBatchId == id && m.RemovedAt == null).ToListAsync(ct);
            foreach (var m in members)
            {
                var order = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == m.OrderId, ct);
                var row = await EvaluateAsync(order, m.QuoteId, true, ct);
                if (!row.MemberValid) return Fail($"Không thể đóng: {row.Code} — {row.Reason}. Hãy xử lý ngoại lệ trước.");
            }
            batch.Status = BatchStatus.Closed; batch.ClosedAt = now; batch.ClosedByUserId = actor; Touch(batch, now);
            return Ok("Đã đóng đợt. Có thể xuất CSV và chuyển đơn sang sản xuất.");
        }, ct);

    // Export only the locked membership + pinned quote/revision. Never substitute current catalogue data.
    public Task<BatchResult> ExportAsync(int id, string token, string actor, CancellationToken ct) =>
        WriteAsync(id, token, async batch =>
        {
            if (batch.Status != BatchStatus.Closed || batch.ClosedAt == null || batch.ClosedByUserId == null)
                return Fail("Chỉ xuất CSV từ đợt đã đóng.");
            var rows = await (from m in db.PreOrderBatchItems.AsNoTracking()
                join o in db.Orders.AsNoTracking() on m.OrderId equals o.Id
                join q in db.Quotes.AsNoTracking() on m.QuoteId equals q.Id
                join l in db.QuoteItems.AsNoTracking() on q.Id equals l.QuoteId
                join r in db.OrderItemRevisions.AsNoTracking() on l.OrderItemRevisionId equals r.Id
                where m.PreOrderBatchId == id && m.RemovedAt == null && q.OrderId == o.Id && l.OrderId == o.Id
                orderby o.OrderCode, l.OrderItemId
                select new { o.OrderCode, q.Id, q.VersionNumber, l.OrderItemId, RevisionId = r.Id, r.RevisionNumber,
                    r.ProductNameSnapshot, r.SizeSnapshot, r.MaterialSnapshot, r.PrintSidesSnapshot, r.Quantity,
                    l.UnitPrice, l.LineTotal }).ToListAsync(ct);
            var locked = await db.PreOrderBatchItems.AsNoTracking().Where(m => m.PreOrderBatchId == id && m.RemovedAt == null).ToListAsync(ct);
            foreach (var m in locked)
            {
                var itemIds = await db.OrderItems.AsNoTracking().Where(i => i.OrderId == m.OrderId).Select(i => i.Id).ToListAsync(ct);
                if (!await db.Quotes.AnyAsync(q => q.Id == m.QuoteId && q.OrderId == m.OrderId && q.Status == QuoteStatus.Accepted && q.AcceptedAt != null, ct) ||
                    itemIds.Count == 0 || !rows.Where(r => r.Id == m.QuoteId).Select(r => r.OrderItemId).OrderBy(i => i).SequenceEqual(itemIds.OrderBy(i => i)))
                    return Fail("Thiếu hoặc sai dòng báo giá đã khóa; không xuất CSV.");
            }
            var revisionIds = rows.Select(r => r.RevisionId).Distinct().ToArray();
            var files = await db.DesignFiles.AsNoTracking().Where(f => f.OrderItemRevisionId.HasValue &&
                revisionIds.Contains(f.OrderItemRevisionId.Value) && f.ReviewStatus == DesignReviewStatus.Approved).ToListAsync(ct);
            var csv = new StringBuilder();
            AppendCsv(csv, "BatchCode", "OrderCode", "QuoteId", "QuoteVersion", "OrderItemId", "RevisionId", "RevisionNumber",
                "Product", "Size", "Material", "PrintSides", "Quantity", "UnitPriceVND", "LineTotalVND",
                "FrontFileId", "FrontFileVersion", "FrontFileName", "BackFileId", "BackFileVersion", "BackFileName");
            foreach (var r in rows)
            {
                var front = files.SingleOrDefault(f => f.OrderItemRevisionId == r.RevisionId && f.Side == PrintSide.Front);
                var back = files.SingleOrDefault(f => f.OrderItemRevisionId == r.RevisionId && f.Side == PrintSide.Back);
                if (front is null || (r.PrintSidesSnapshot == 2 && back is null)) return Fail("Thiếu file đã duyệt của revision đã khóa; không xuất CSV.");
                AppendCsv(csv, batch.BatchCode, r.OrderCode, r.Id, r.VersionNumber, r.OrderItemId, r.RevisionId, r.RevisionNumber,
                    r.ProductNameSnapshot, r.SizeSnapshot, r.MaterialSnapshot, r.PrintSidesSnapshot, r.Quantity,
                    r.UnitPrice, r.LineTotal, front.Id, front.VersionNumber, front.OriginalFileName,
                    r.PrintSidesSnapshot == 2 ? back?.Id : null, r.PrintSidesSnapshot == 2 ? back?.VersionNumber : null,
                    r.PrintSidesSnapshot == 2 ? back?.OriginalFileName : null);
            }
            var now = Now; batch.ExportedAt = now; batch.ExportedByUserId = actor; Touch(batch, now);
            return new BatchResult(true, "Đã tạo CSV.", new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), $"preorder-{batch.Id}.csv");
        }, ct);

    private static void AppendCsv(StringBuilder csv, params object?[] cells)
    {
        csv.Append(string.Join(",", cells.Select(cell =>
        {
            var value = Convert.ToString(cell, CultureInfo.InvariantCulture) ?? "";
            var trimmed = value.TrimStart();
            // Guard spreadsheet formula injection in text fields; quote and escape every field.
            if (cell is string && (value.StartsWith('\t') || value.StartsWith('\r') || value.StartsWith('\n') ||
                (trimmed.Length > 0 && "=+-@＝＋－＠".Contains(trimmed[0])))) value = "'" + value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }))).Append("\r\n");
    }
}

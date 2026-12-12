using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed partial class CustomerOrders(AppDbContext db, TimeProvider clock, QuoteVouchers vouchers)
{
    private const int PageSize = 10;

    public async Task<CustomerOrdersViewModel> ListAsync(string userId, OrderStatus? status, int page,
        CancellationToken ct)
    {
        page = Math.Max(1, page);
        var query = db.Orders.AsNoTracking().Where(order => order.UserId == userId);
        if (status.HasValue) query = query.Where(order => order.Status == status.Value);
        var count = await query.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        page = Math.Min(page, totalPages);
        var rows = await query.OrderByDescending(order => order.CreatedAt)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(order => new
            {
                order.Id, order.OrderCode, order.CreatedAt, order.Status,
                Quote = db.Quotes.Where(quote => quote.OrderId == order.Id)
                    .OrderByDescending(quote => quote.VersionNumber).Select(quote => (long?)quote.TotalAmount).FirstOrDefault(),
                Payment = (from payment in db.Payments
                           join quote in db.Quotes on payment.QuoteId equals quote.Id
                           where quote.OrderId == order.Id
                           orderby payment.CreatedAt descending
                           select (PaymentStatus?)payment.Status).FirstOrDefault()
            }).ToListAsync(ct);

        return new CustomerOrdersViewModel
        {
            Orders = rows.Select(row => new CustomerOrderRow(row.Id, row.OrderCode, row.CreatedAt,
                row.Quote, row.Status, row.Payment)).ToList(),
            StatusFilter = status,
            Page = page,
            TotalPages = count == 0 ? 0 : totalPages
        };
    }

    public async Task<CustomerOrderDetailsViewModel?> DetailsAsync(string userId, int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == orderId && item.UserId == userId, ct);
        if (order is null) return null;

        var orderItems = await db.OrderItems.AsNoTracking().Where(item => item.OrderId == orderId)
            .Select(item => new { item.Id, ProductName = item.Product.Name, ProductSlug = item.Product.Slug }).ToListAsync(ct);
        var orderItemIds = orderItems.Select(item => item.Id).ToArray();
        var revisionRows = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => orderItemIds.Contains(revision.OrderItemId))
            .OrderBy(revision => revision.OrderItemId).ThenByDescending(revision => revision.RevisionNumber)
            .Select(revision => new
            {
                revision.Id, revision.OrderItemId, revision.ProductNameSnapshot, revision.SizeSnapshot,
                revision.MaterialSnapshot, revision.PrintSidesSnapshot, revision.Quantity,
                revision.ReviewStatus, revision.RejectionReason
            }).ToListAsync(ct);
        var latestRevisions = revisionRows.GroupBy(revision => revision.OrderItemId)
            .ToDictionary(group => group.Key, group => group.First());
        var latestRevisionIds = latestRevisions.Values.Select(revision => revision.Id).ToArray();
        var designRows = await db.DesignFiles.AsNoTracking()
            .Where(file => file.OrderItemRevisionId.HasValue && latestRevisionIds.Contains(file.OrderItemRevisionId.Value))
            .Select(file => new
            {
                RevisionId = file.OrderItemRevisionId!.Value, file.Id, file.Side, file.OriginalFileName,
                file.ReviewStatus, file.RejectionReason
            })
            .ToListAsync(ct);
        var itemRows = orderItems.Select(item => latestRevisions.TryGetValue(item.Id, out var revision)
            ? new CustomerOrderLine(item.Id, revision.ProductNameSnapshot, revision.SizeSnapshot,
                revision.MaterialSnapshot, revision.PrintSidesSnapshot, revision.Quantity, null, null,
                designRows.Where(file => file.RevisionId == revision.Id)
                    .Select(file => new CustomerDesignFile(file.Side, file.OriginalFileName, file.ReviewStatus,
                        file.Id, file.RejectionReason)).ToList(),
                revision.ReviewStatus, revision.RejectionReason)
            : new CustomerOrderLine(item.Id, item.ProductName, "Đang cập nhật", "Đang cập nhật", 0, 0, null, null))
            .Select(line => line with { ProductSlug = orderItems.First(item => item.Id == line.OrderItemId).ProductSlug })
            .ToList();

        var quoteRows = await db.Quotes.AsNoTracking().Where(quote => quote.OrderId == orderId)
            .OrderByDescending(quote => quote.VersionNumber).ToListAsync(ct);
        var quoteIds = quoteRows.Select(quote => quote.Id).ToArray();
        var quoteLineRows = await (from line in db.QuoteItems.AsNoTracking()
                                   join revision in db.OrderItemRevisions.AsNoTracking()
                                       on line.OrderItemRevisionId equals revision.Id
                                   where quoteIds.Contains(line.QuoteId)
                                   select new { line.QuoteId, line.OrderItemId, revision.ProductNameSnapshot, revision.SizeSnapshot,
                                       revision.MaterialSnapshot, revision.Quantity, line.UnitPrice, line.LineTotal })
            .ToListAsync(ct);
        var quotes = quoteRows.Select(quote => new CustomerQuote(quote,
            quoteLineRows.Where(line => line.QuoteId == quote.Id)
                .Select(line => new CustomerQuoteLine(line.OrderItemId, line.ProductNameSnapshot, line.SizeSnapshot,
                    line.MaterialSnapshot, line.Quantity, line.UnitPrice, line.LineTotal)).ToList())).ToList();
        var payments = await (from payment in db.Payments.AsNoTracking()
                              join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
                              where quote.OrderId == orderId
                              orderby payment.CreatedAt descending
                              select payment).ToListAsync(ct);
        var history = await db.OrderStatusHistory.AsNoTracking().Where(entry => entry.OrderId == orderId)
            .OrderBy(entry => entry.ChangedAt).ThenBy(entry => entry.Id).ToListAsync(ct);

        var currentQuote = quoteRows.FirstOrDefault(quote => quote.Status is QuoteStatus.Sent or QuoteStatus.Accepted);
        var currentLines = currentQuote is null ? [] : quoteLineRows.Where(line => line.QuoteId == currentQuote.Id).ToList();
        var itemDetails = itemRows.Select(item =>
        {
            var quoteLine = currentLines.FirstOrDefault(line => line.OrderItemId == item.OrderItemId);
            return item with { UnitPrice = quoteLine?.UnitPrice, LineTotal = quoteLine?.LineTotal };
        }).ToList();

        return new CustomerOrderDetailsViewModel
        {
            Order = order,
            Items = itemDetails,
            Quotes = quotes,
            Payments = payments,
            History = history,
            CanCancel = await CanCancelAsync(order, ct)
        };
    }

    public async Task<CustomerPaymentViewModel?> PaymentPageAsync(string userId, int quoteId, CancellationToken ct)
    {
        var quote = await db.Quotes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == quoteId, ct);
        if (quote is null) return null;
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == quote.OrderId &&
            item.UserId == userId, ct);
        if (order is null || quote.Status != QuoteStatus.Accepted || order.Status != OrderStatus.AwaitingPayment || quote.TotalAmount <= 0)
            return null;
        var payments = await db.Payments.AsNoTracking().Where(payment => payment.QuoteId == quoteId)
            .OrderByDescending(payment => payment.CreatedAt).ToListAsync(ct);
        return new CustomerPaymentViewModel { Quote = quote, Order = order, Payments = payments,
            IdempotencyKey = Guid.NewGuid().ToString("N") };
    }

    public async Task<QuoteActionResult> AcceptQuoteAsync(string userId, int quoteId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == quoteId, ct);
        if (quote is null) return QuoteActionResult.NotFound;
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId && item.UserId == userId, ct);
        if (order is null) return QuoteActionResult.NotFound;
        var now = clock.GetUtcNow().UtcDateTime;
        if (quote.Status != QuoteStatus.Sent || order.Status != OrderStatus.AwaitingQuoteConfirmation ||
            (quote.ExpiresAt.HasValue && quote.ExpiresAt.Value <= now)) return QuoteActionResult.NotEligible;
        if (!await QuoteIsCurrentAndCompleteAsync(quote, order, ct)) return QuoteActionResult.NotEligible;
        // GD5-17: re-check the voucher on the server before the total is locked.
        if (await vouchers.RecheckForAcceptAsync(quote, userId, ct) != QuoteVoucherStatus.Ready)
            return QuoteActionResult.VoucherInvalid;

        quote.Status = QuoteStatus.Accepted;
        quote.AcceptedAt = now;
        order.Status = OrderStatus.AwaitingPayment;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = OrderStatus.AwaitingQuoteConfirmation,
            NewStatus = OrderStatus.AwaitingPayment, ChangedByUserId = userId, ChangedAt = now,
            Note = $"Khách hàng xác nhận báo giá phiên bản {quote.VersionNumber}."
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return QuoteActionResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return QuoteActionResult.Conflict;
        }
    }

    public async Task<PaymentActionResult> SimulatePaymentAsync(string userId, SimulatedPaymentForm form,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(form.IdempotencyKey) || form.IdempotencyKey.Length > 80 ||
            !Enum.IsDefined(form.Outcome)) return PaymentActionResult.Invalid;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var quote = await db.Quotes.SingleOrDefaultAsync(item => item.Id == form.QuoteId, ct);
        if (quote is null) return PaymentActionResult.NotFound;
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == quote.OrderId && item.UserId == userId, ct);
        if (order is null) return PaymentActionResult.NotFound;
        if (await db.Payments.AnyAsync(payment => payment.IdempotencyKey == form.IdempotencyKey, ct))
            return PaymentActionResult.AlreadyProcessed;
        var now = clock.GetUtcNow().UtcDateTime;
        if (quote.Status != QuoteStatus.Accepted || order.Status != OrderStatus.AwaitingPayment || quote.TotalAmount <= 0 ||
            (quote.ExpiresAt.HasValue && quote.ExpiresAt.Value <= now)) return PaymentActionResult.NotEligible;
        if (await db.Payments.AnyAsync(payment => payment.QuoteId == quote.Id &&
            (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded ||
             payment.Status == PaymentStatus.ReceivedUnapplied), ct))
            return PaymentActionResult.AlreadyProcessed;
        // GD5-17: check voucher usage limits in the same transaction that creates the payment.
        if (await vouchers.RecheckUsageAsync(quote, userId, ct) != QuoteVoucherStatus.Ready)
            return PaymentActionResult.VoucherInvalid;

        var succeeded = form.Outcome == SimulatedPaymentOutcome.Succeeded;
        var payment = new Payment
        {
            QuoteId = quote.Id,
            PaymentCode = $"SIM-{Guid.NewGuid():N}"[..20].ToUpperInvariant(),
            Provider = "Simulation",
            IdempotencyKey = form.IdempotencyKey,
            Amount = quote.TotalAmount,
            ReceivedAmount = succeeded ? quote.TotalAmount : null,
            ReceivedCurrency = succeeded ? "VND" : null,
            Currency = "VND",
            Status = form.Outcome switch
            {
                SimulatedPaymentOutcome.Succeeded => PaymentStatus.Succeeded,
                SimulatedPaymentOutcome.Failed => PaymentStatus.Failed,
                _ => PaymentStatus.Cancelled
            },
            ReconciliationStatus = ReconciliationStatus.None,
            CreatedAt = now,
            PaidAt = succeeded ? now : null,
            VerifiedAt = now,
            FailureReason = form.Outcome == SimulatedPaymentOutcome.Failed ? "Giao dịch thất bại trong mô phỏng." : null
        };
        db.Payments.Add(payment);
        if (succeeded)
        {
            order.Status = OrderStatus.Paid;
            order.UpdatedAt = now;
            order.ConcurrencyToken = Guid.NewGuid().ToString("N");
            db.OrderStatusHistory.Add(new OrderStatusHistory
            {
                OrderId = order.Id, PreviousStatus = OrderStatus.AwaitingPayment, NewStatus = OrderStatus.Paid,
                ChangedByUserId = userId, ChangedAt = now,
                Note = "Thanh toán mô phỏng được xác nhận trong môi trường thử nghiệm."
            });
        }
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return succeeded ? PaymentActionResult.SimulatedSuccess : PaymentActionResult.SimulatedFailure;
        }
        catch (DbUpdateConcurrencyException)
        {
            return PaymentActionResult.Conflict;
        }
        catch (DbUpdateException)
        {
            return PaymentActionResult.AlreadyProcessed;
        }
    }

    public async Task<CancelOrderResult> CancelAsync(string userId, int orderId, string? reason, CancellationToken ct)
    {
        reason = reason?.Trim();
        if (reason?.Length > 500) return CancelOrderResult.InvalidReason;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId && item.UserId == userId, ct);
        if (order is null) return CancelOrderResult.NotFound;
        if (order.Status is not (OrderStatus.PendingReview or OrderStatus.RevisionRequired or
            OrderStatus.AwaitingQuoteConfirmation or OrderStatus.AwaitingPayment)) return CancelOrderResult.NotEligible;

        var quoteIds = await db.Quotes.Where(quote => quote.OrderId == orderId).Select(quote => quote.Id).ToListAsync(ct);
        if (await db.Payments.AnyAsync(payment => quoteIds.Contains(payment.QuoteId) &&
            (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded ||
             payment.Status == PaymentStatus.ReceivedUnapplied), ct))
            return CancelOrderResult.PaymentNeedsResolution;

        var now = clock.GetUtcNow().UtcDateTime;
        var previous = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = now;
        order.CancellationReason = string.IsNullOrWhiteSpace(reason) ? "Khách hàng yêu cầu hủy đơn." : reason;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        var quotes = await db.Quotes.Where(quote => quote.OrderId == orderId &&
            (quote.Status == QuoteStatus.Draft || quote.Status == QuoteStatus.Sent || quote.Status == QuoteStatus.Accepted))
            .ToListAsync(ct);
        foreach (var quote in quotes)
        {
            quote.Status = QuoteStatus.Superseded;
            quote.SupersededAt = now;
        }
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = previous, NewStatus = OrderStatus.Cancelled,
            ChangedByUserId = userId, ChangedAt = now, Note = order.CancellationReason
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return CancelOrderResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return CancelOrderResult.Conflict;
        }
    }

    private async Task<bool> CanCancelAsync(Order order, CancellationToken ct)
    {
        if (order.Status is not (OrderStatus.PendingReview or OrderStatus.RevisionRequired or
            OrderStatus.AwaitingQuoteConfirmation or OrderStatus.AwaitingPayment)) return false;
        var quoteIds = db.Quotes.Where(quote => quote.OrderId == order.Id).Select(quote => quote.Id);
        return !await db.Payments.AnyAsync(payment => quoteIds.Contains(payment.QuoteId) &&
            (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded ||
             payment.Status == PaymentStatus.ReceivedUnapplied), ct);
    }

    private async Task<bool> QuoteIsCurrentAndCompleteAsync(Quote quote, Order order, CancellationToken ct)
    {
        var orderItems = await db.OrderItems.Where(item => item.OrderId == order.Id).Select(item => item.Id).ToListAsync(ct);
        var quoteItems = await db.QuoteItems.Where(item => item.QuoteId == quote.Id)
            .Select(item => new { item.OrderItemId, item.OrderItemRevisionId, item.UnitPrice, item.LineTotal }).ToListAsync(ct);
        if (orderItems.Count == 0 || quoteItems.Count != orderItems.Count ||
            quoteItems.Select(item => item.OrderItemId).Distinct().Count() != orderItems.Count ||
            quoteItems.Any(item => !orderItems.Contains(item.OrderItemId)) ||
            quote.Subtotal != quoteItems.Sum(item => item.LineTotal) ||
            quote.TotalAmount != quote.Subtotal - quote.DiscountAmount + quote.ShippingFeeAmount || quote.TotalAmount <= 0)
            return false;

        foreach (var item in quoteItems)
        {
            var latestRevisionId = await db.OrderItemRevisions.Where(revision => revision.OrderItemId == item.OrderItemId)
                .OrderByDescending(revision => revision.RevisionNumber).Select(revision => (int?)revision.Id).FirstOrDefaultAsync(ct);
            if (latestRevisionId != item.OrderItemRevisionId) return false;
            var revision = await db.OrderItemRevisions.SingleOrDefaultAsync(revision => revision.Id == item.OrderItemRevisionId, ct);
            if (revision is null || revision.ReviewStatus != DesignReviewStatus.Approved) return false;
            var approvedSides = await db.DesignFiles.Where(file => file.OrderItemRevisionId == revision.Id &&
                file.ReviewStatus == DesignReviewStatus.Approved).Select(file => file.Side).ToListAsync(ct);
            if (!approvedSides.Contains(PrintSide.Front) ||
                (revision.PrintSidesSnapshot == 2 && !approvedSides.Contains(PrintSide.Back))) return false;
            if ((decimal)item.UnitPrice * revision.Quantity != item.LineTotal) return false;
        }
        return true;
    }
}

public enum QuoteActionResult { Success, NotFound, NotEligible, Conflict, VoucherInvalid }
public enum PaymentActionResult { SimulatedSuccess, SimulatedFailure, AlreadyProcessed, NotFound, NotEligible, Invalid, Conflict, VoucherInvalid }
public enum CancelOrderResult { Success, NotFound, NotEligible, PaymentNeedsResolution, InvalidReason, Conflict }

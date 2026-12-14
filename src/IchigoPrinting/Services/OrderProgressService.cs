using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public enum OrderProgressResult { Success, NotFound, InvalidTransition, NotEligible, Conflict }

public sealed class OrderProgressService(AppDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<OrderStatus>> GetAvailableNextStatusesAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return [];

        return order.Status switch
        {
            OrderStatus.Batched when await IsEligibleForProductionAsync(orderId, ct) => [OrderStatus.InProduction],
            OrderStatus.Batched => [],
            // Store pickup is completed with the pickup code (ConfirmPickupAsync), never from this list.
            OrderStatus.ReadyForPickup => [],
            _ => NextStatus(order.Status, order.DeliveryMethod) is { } next ? [next] : []
        };
    }

    /// <summary>
    /// The one forward path after payment: production in Korea, the trip to Vietnam, the Ho Chi Minh City
    /// warehouse, then delivery by GHN or store pickup. Each step writes OrderStatusHistory, so the customer
    /// gets a notification (GD5-18) and an email.
    /// </summary>
    public static OrderStatus? NextStatus(OrderStatus current, DeliveryMethod method) => current switch
    {
        OrderStatus.Batched => OrderStatus.InProduction,
        OrderStatus.InProduction => OrderStatus.InTransitToVietnam,
        OrderStatus.InTransitToVietnam => OrderStatus.ArrivedAtWarehouse,
        OrderStatus.ArrivedAtWarehouse => method == DeliveryMethod.StorePickup ? OrderStatus.ReadyForPickup : OrderStatus.Shipping,
        OrderStatus.Shipping => OrderStatus.Completed,
        OrderStatus.ReadyForPickup => OrderStatus.Completed,
        _ => null
    };

    /// <param name="actorId">Staff user, or null for the system (GHN tracking sync).</param>
    public async Task<OrderProgressResult> UpdateStatusAsync(
        string? actorId, int orderId, OrderStatus newStatus, string? note, string? trackingNumber,
        DateTime? estimatedDeliveryAt, CancellationToken ct)
    {
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        trackingNumber = string.IsNullOrWhiteSpace(trackingNumber) ? null : trackingNumber.Trim();
        if (note?.Length > 1000 || trackingNumber?.Length > 200 || !Enum.IsDefined(newStatus)) return OrderProgressResult.InvalidTransition;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return OrderProgressResult.NotFound;

        if (order.Status == OrderStatus.Batched && newStatus == OrderStatus.InProduction &&
            !await IsEligibleForProductionAsync(orderId, ct)) return OrderProgressResult.NotEligible;

        var allowed = order.Status switch
        {
            OrderStatus.Batched => newStatus == OrderStatus.InProduction &&
                                   await IsEligibleForProductionAsync(orderId, ct),
            OrderStatus.ReadyForPickup => false,
            _ => NextStatus(order.Status, order.DeliveryMethod) == newStatus
        };
        if (!allowed) return OrderProgressResult.InvalidTransition;

        var previous = order.Status;
        var now = clock.GetUtcNow().UtcDateTime;
        // The progress form re-posts the current tracking number and date; only a real change belongs in the history note.
        var trackingChanged = trackingNumber is not null && trackingNumber != order.TrackingNumber;
        var etaChanged = estimatedDeliveryAt is { } eta &&
            order.EstimatedDeliveryAt?.Date != DateTime.SpecifyKind(eta.Date, DateTimeKind.Utc).Date;
        order.Status = newStatus;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        if (trackingNumber is not null) order.TrackingNumber = trackingNumber;
        if (estimatedDeliveryAt is { } estimated)
            order.EstimatedDeliveryAt = DateTime.SpecifyKind(estimated.Date, DateTimeKind.Utc);
        if (newStatus == OrderStatus.Completed) order.CompletedAt = now;
        string? pickupNote = null;
        if (newStatus == OrderStatus.ReadyForPickup)
        {
            order.PickupCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            pickupNote = "Mã nhận hàng đã được gửi qua email.";
        }
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = previous, NewStatus = newStatus,
            ChangedByUserId = actorId, ChangedAt = now,
            Note = string.Join("; ", new[]
            {
                note,
                pickupNote,
                trackingChanged ? $"Mã vận đơn: {trackingNumber}" : null,
                etaChanged ? $"Dự kiến giao: {estimatedDeliveryAt!.Value:dd/MM/yyyy}" : null
            }.Where(value => !string.IsNullOrWhiteSpace(value))) is { Length: > 0 } historyNote ? historyNote : null
        });

        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return OrderProgressResult.Success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return OrderProgressResult.Conflict;
        }
        catch (DbUpdateException ex) when (ContainsSqliteBusy(ex))
        {
            return OrderProgressResult.Conflict;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 5 || ex.SqliteErrorCode == 6)
        {
            return OrderProgressResult.Conflict;
        }
    }

    /// <summary>Hands a store pickup order over: the customer shows the six-digit code from the email.</summary>
    public async Task<OrderProgressResult> ConfirmPickupAsync(string actorId, int orderId, string? code, CancellationToken ct)
    {
        code = code?.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return OrderProgressResult.NotFound;
        if (order.Status != OrderStatus.ReadyForPickup || order.PickupCode is null) return OrderProgressResult.InvalidTransition;
        if (code is null || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(code), System.Text.Encoding.ASCII.GetBytes(order.PickupCode)))
            return OrderProgressResult.NotEligible;
        var now = clock.GetUtcNow().UtcDateTime;
        order.Status = OrderStatus.Completed;
        order.CompletedAt = now;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = OrderStatus.ReadyForPickup, NewStatus = OrderStatus.Completed,
            ChangedByUserId = actorId, ChangedAt = now, Note = "Khách đã nhận hàng tại cửa hàng (đã đối chiếu mã nhận hàng)."
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return OrderProgressResult.Success;
        }
        catch (DbUpdateConcurrencyException) { return OrderProgressResult.Conflict; }
    }

    /// <summary>Moves every order of a pre-order batch one step (production, shipped from Korea, arrived).</summary>
    public async Task<(int Updated, int Skipped)> UpdateBatchAsync(string actorId, int batchId, OrderStatus newStatus,
        string? note, CancellationToken ct)
    {
        if (newStatus is not (OrderStatus.InProduction or OrderStatus.InTransitToVietnam or OrderStatus.ArrivedAtWarehouse))
            return (0, 0);
        var orderIds = await db.PreOrderBatchItems.AsNoTracking()
            .Where(item => item.PreOrderBatchId == batchId && item.RemovedAt == null)
            .Select(item => item.OrderId).ToListAsync(ct);
        var updated = 0;
        foreach (var orderId in orderIds)
        {
            if (await UpdateStatusAsync(actorId, orderId, newStatus, note, null, null, ct) == OrderProgressResult.Success)
                updated++;
        }
        return (updated, orderIds.Count - updated);
    }

    private async Task<bool> IsEligibleForProductionAsync(int orderId, CancellationToken ct)
    {
        var activeMemberships = await db.PreOrderBatchItems.AsNoTracking()
            .Where(item => item.OrderId == orderId && item.RemovedAt == null)
            .Select(item => new { item.QuoteId, item.PreOrderBatchId })
            .ToListAsync(ct);
        if (activeMemberships.Count != 1) return false;
        var membership = activeMemberships[0];

        if (!await db.PreOrderBatches.AnyAsync(batch => batch.Id == membership.PreOrderBatchId &&
                batch.Status == BatchStatus.Closed && batch.ClosedAt != null && batch.ClosedByUserId != null, ct))
            return false;

        var quote = await db.Quotes.AsNoTracking().SingleOrDefaultAsync(item =>
            item.Id == membership.QuoteId && item.OrderId == orderId && item.Status == QuoteStatus.Accepted, ct);
        if (quote is null) return false;

        var quoteLines = await db.QuoteItems.AsNoTracking().Where(item =>
                item.QuoteId == quote.Id && item.OrderId == orderId)
            .Select(item => new { item.OrderItemId, item.OrderItemRevisionId })
            .ToListAsync(ct);
        var orderItems = await db.OrderItems.AsNoTracking().Where(item => item.OrderId == orderId)
            .Select(item => item.Id).ToListAsync(ct);
        if (orderItems.Count == 0 || quoteLines.Count != orderItems.Count ||
            !quoteLines.Select(line => line.OrderItemId).OrderBy(id => id)
                .SequenceEqual(orderItems.OrderBy(id => id)) ||
            await db.Payments.AnyAsync(payment => payment.QuoteId == quote.Id &&
                payment.ReconciliationStatus == ReconciliationStatus.Required, ct)) return false;

        var paid = await db.Payments.AnyAsync(payment => payment.QuoteId == quote.Id &&
            payment.Status == PaymentStatus.Succeeded && payment.Amount == quote.TotalAmount &&
            payment.ReceivedAmount == payment.Amount &&
            payment.Currency == "VND" && payment.ReceivedCurrency == payment.Currency &&
            payment.VerifiedAt != null && payment.ReconciliationStatus != ReconciliationStatus.Required, ct);
        if (!paid) return false;

        foreach (var line in quoteLines)
        {
            var latest = await db.OrderItemRevisions.AsNoTracking().Where(revision => revision.OrderItemId == line.OrderItemId)
                .OrderByDescending(revision => revision.RevisionNumber).Select(revision => new
                {
                    revision.Id, revision.ReviewStatus, revision.PrintSidesSnapshot
                }).FirstOrDefaultAsync(ct);
            if (latest is null || latest.Id != line.OrderItemRevisionId ||
                latest.ReviewStatus != DesignReviewStatus.Approved) return false;

            var approvedSides = await db.DesignFiles.AsNoTracking().Where(file =>
                    file.OrderItemRevisionId == latest.Id && file.ReviewStatus == DesignReviewStatus.Approved)
                .Select(file => file.Side).ToListAsync(ct);
            if (!approvedSides.Contains(PrintSide.Front) ||
                (latest.PrintSidesSnapshot == 2 && !approvedSides.Contains(PrintSide.Back))) return false;
        }
        return true;
    }

    private static bool ContainsSqliteBusy(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException!)
        {
            if (current is SqliteException sqlite && sqlite.SqliteErrorCode is 5 or 6) return true;
            if (current.InnerException is null) break;
        }
        return false;
    }
}

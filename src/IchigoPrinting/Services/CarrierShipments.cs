using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed record CarrierActionResult(bool Ok, string Message);

/// <summary>
/// Hands a home delivery order to GHN once it is in the Ho Chi Minh City warehouse, and follows the GHN status.
/// Creating the shipment moves the order to Shipping with the GHN code as tracking number; "delivered" from GHN
/// completes the order. Every move goes through OrderProgressService, so history, notification and email stay the same.
/// </summary>
public sealed class CarrierShipments(AppDbContext db, GhnShipping carrier, OrderProgressService progress, TimeProvider clock)
{
    public bool IsConfigured => carrier.IsConfigured;

    public async Task<CarrierActionResult> CreateAsync(string actorId, int orderId, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return new(false, "Không tìm thấy đơn hàng.");
        if (order.Status != OrderStatus.ArrivedAtWarehouse || order.DeliveryMethod != DeliveryMethod.HomeDelivery)
            return new(false, "Chỉ tạo vận đơn cho đơn giao tận nơi đã về kho TP.HCM.");
        if (!string.IsNullOrWhiteSpace(order.TrackingNumber))
            return new(false, "Đơn đã có mã vận đơn.");
        if (order.CarrierWardId is null)
            return new(false, "Đơn chưa có phường/xã theo danh mục Giao Hàng Nhanh. Cập nhật thông tin giao hàng trước.");
        var lines = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => db.OrderItems.Any(item => item.Id == revision.OrderItemId && item.OrderId == orderId))
            .Select(revision => new { revision.OrderItemId, revision.RevisionNumber, revision.Quantity, revision.ProductNameSnapshot })
            .ToListAsync(ct);
        var latest = lines.GroupBy(line => line.OrderItemId).Select(group => group.OrderByDescending(line => line.RevisionNumber).First()).ToList();
        var content = string.Join(", ", latest.Select(line => $"{line.ProductNameSnapshot} x{line.Quantity}"));
        if (content.Length > 200) content = content[..200];
        var shipment = await carrier.CreateShipmentAsync(order.OrderCode, order.RecipientName, order.PhoneNumber, order.AddressLine,
            order.Ward, order.ProvinceOrCity, latest.Sum(line => (long)line.Quantity), content, ct);
        if (!shipment.Created) return new(false, shipment.Error ?? GhnShipping.Describe("error"));
        var moved = await progress.UpdateStatusAsync(actorId, orderId, OrderStatus.Shipping, "Đã tạo vận đơn Giao Hàng Nhanh.",
            shipment.OrderCode, shipment.ExpectedDelivery, ct);
        return moved == OrderProgressResult.Success
            ? new(true, $"Đã tạo vận đơn Giao Hàng Nhanh {shipment.OrderCode}.")
            // GHN already has the parcel; keep the code so staff can enter it by hand instead of creating a second one.
            : new(false, $"GHN đã tạo vận đơn {shipment.OrderCode} nhưng chưa cập nhật được đơn. Nhập mã này vào ô mã vận đơn.");
    }

    /// <summary>
    /// Reads the GHN status of one shipping order. Completed: the order was completed by this call.
    /// Issue: GHN just reported a problem the customer should know about (failed delivery, return, lost).
    /// </summary>
    public async Task<CarrierSyncResult> SyncAsync(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is not { Status: OrderStatus.Shipping } || string.IsNullOrWhiteSpace(order.TrackingNumber)) return new(false, null);
        var status = await carrier.ShipmentStatusAsync(order.TrackingNumber, ct);
        if (status is null) return new(false, null);
        var described = Describe(status);
        var changed = described != order.CarrierStatus;
        order.CarrierStatus = described;
        order.CarrierSyncedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        if (status != "delivered")
            return new(false, changed && IsIssue(status) ? described : null);
        return new(await progress.UpdateStatusAsync(null, orderId, OrderStatus.Completed,
            "Giao Hàng Nhanh xác nhận đã giao hàng thành công.", null, null, ct) == OrderProgressResult.Success, null);
    }

    private static bool IsIssue(string status) => status is "delivery_fail" or "waiting_to_return" or "return" or
        "return_transporting" or "return_sorting" or "returning" or "returned" or "cancel" or "exception" or "damage" or "lost";

    // GHN order statuses (developer documentation) in the words shown to customers and staff.
    public static string Describe(string status) => status switch
    {
        "ready_to_pick" or "picking" or "money_collect_picking" => "Chờ lấy hàng",
        "picked" or "storing" or "transporting" or "sorting" => "Đang trung chuyển",
        "delivering" or "money_collect_delivering" => "Đang giao",
        "delivered" => "Đã giao",
        "delivery_fail" => "Giao chưa thành công",
        "waiting_to_return" or "return" or "return_transporting" or "return_sorting" or "returning" => "Đang hoàn về",
        "returned" => "Đã hoàn về kho",
        "cancel" => "Vận đơn đã hủy",
        "exception" or "damage" or "lost" => "Có sự cố, nhân viên đang xử lý",
        _ => status
    };
}

/// <summary>Every 30 minutes, reads GHN status for orders being delivered and completes the delivered ones.</summary>
public sealed class CarrierTrackingSync(IServiceScopeFactory scopes, ILogger<CarrierTrackingSync> log) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var shipments = scope.ServiceProvider.GetRequiredService<CarrierShipments>();
                if (!shipments.IsConfigured) continue;
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var notifications = scope.ServiceProvider.GetRequiredService<Notifications>();
                var ids = await db.Orders.AsNoTracking()
                    .Where(order => order.Status == OrderStatus.Shipping && order.TrackingNumber != null)
                    .Select(order => order.Id).ToListAsync(stoppingToken);
                foreach (var id in ids)
                {
                    var result = await shipments.SyncAsync(id, stoppingToken);
                    if (result.Completed) await notifications.OrderStatusChangedAsync(id, notifications.BaseUrl(), stoppingToken);
                    else if (result.Issue is { } issue) await notifications.CarrierIssueAsync(id, issue, notifications.BaseUrl(), stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                log.LogWarning(exception, "GHN tracking sync failed; it runs again in 30 minutes.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

public sealed record CarrierSyncResult(bool Completed, string? Issue);

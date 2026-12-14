using IchigoPrinting.Models;

namespace IchigoPrinting.Services;

/// <summary>
/// What staff do next for an order, shown on the order list and at the top of the order page so the work from
/// design review to delivery reads as one path instead of separate screens.
/// </summary>
public static class StaffWorkflow
{
    // Statuses where the next move belongs to staff (the others wait for the customer, GHN or nothing).
    public static readonly OrderStatus[] NeedsStaff =
    [
        OrderStatus.PendingReview, OrderStatus.Paid, OrderStatus.Batched, OrderStatus.InProduction,
        OrderStatus.InTransitToVietnam, OrderStatus.ArrivedAtWarehouse, OrderStatus.ReadyForPickup, OrderStatus.OnHold
    ];

    public static readonly string[] Steps =
        ["Gửi yêu cầu", "Báo giá", "Thanh toán", "Xếp đợt", "Sản xuất và vận chuyển", "Giao hoặc nhận hàng", "Hoàn thành"];

    public static string NextAction(OrderStatus status, bool designsApproved = false) => status switch
    {
        OrderStatus.PendingReview => designsApproved ? "Lập và gửi báo giá" : "Duyệt thiết kế",
        OrderStatus.RevisionRequired => "Chờ khách tải thiết kế mới",
        OrderStatus.AwaitingQuoteConfirmation => "Chờ khách xác nhận báo giá",
        OrderStatus.AwaitingPayment => "Chờ khách thanh toán",
        OrderStatus.Paid => "Thêm vào đợt pre-order",
        OrderStatus.Batched => "Chốt đợt, rồi chuyển sang sản xuất",
        OrderStatus.InProduction => "Báo hàng đã gửi về Việt Nam",
        OrderStatus.InTransitToVietnam => "Xác nhận hàng về kho TP.HCM",
        OrderStatus.ArrivedAtWarehouse => "Tạo vận đơn hoặc báo khách đến nhận",
        OrderStatus.Shipping => "Theo dõi Giao Hàng Nhanh",
        OrderStatus.ReadyForPickup => "Giao hàng khi khách đưa mã nhận",
        OrderStatus.OnHold => "Xử lý đơn tạm giữ",
        _ => "Không cần thao tác"
    };
}

namespace IchigoPrinting.Models;

/// <summary>One Vietnamese label per order status, shared by customer, staff, admin, chat and email.</summary>
public static class OrderStatusText
{
    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.PendingReview => "Chờ duyệt thiết kế",
        OrderStatus.RevisionRequired => "Cần chỉnh sửa",
        OrderStatus.AwaitingQuoteConfirmation => "Chờ xác nhận báo giá",
        OrderStatus.AwaitingPayment => "Chờ thanh toán",
        OrderStatus.Paid => "Đã thanh toán",
        OrderStatus.Batched => "Đã xếp đợt sản xuất",
        OrderStatus.InProduction => "Đang sản xuất tại Hàn Quốc",
        OrderStatus.InTransitToVietnam => "Đang vận chuyển về Việt Nam",
        OrderStatus.ArrivedAtWarehouse => "Đã về kho TP.HCM",
        OrderStatus.ReadyForPickup => "Sẵn sàng nhận tại cửa hàng",
        OrderStatus.Shipping => "Đang giao hàng",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        OrderStatus.OnHold => "Tạm giữ",
        _ => status.ToString()
    };

    // Statuses in the order an order moves through them, for filter lists.
    public static readonly OrderStatus[] InFlowOrder =
    [
        OrderStatus.PendingReview, OrderStatus.RevisionRequired, OrderStatus.AwaitingQuoteConfirmation,
        OrderStatus.AwaitingPayment, OrderStatus.Paid, OrderStatus.Batched, OrderStatus.InProduction,
        OrderStatus.InTransitToVietnam, OrderStatus.ArrivedAtWarehouse, OrderStatus.Shipping,
        OrderStatus.ReadyForPickup, OrderStatus.Completed, OrderStatus.OnHold, OrderStatus.Cancelled
    ];

    // Step in the customer progress bar (1 = gửi yêu cầu ... 7 = hoàn thành).
    public static int Step(OrderStatus status) => status switch
    {
        OrderStatus.PendingReview or OrderStatus.RevisionRequired => 1,
        OrderStatus.AwaitingQuoteConfirmation => 2,
        OrderStatus.AwaitingPayment => 3,
        OrderStatus.Paid or OrderStatus.Batched => 4,
        OrderStatus.InProduction or OrderStatus.InTransitToVietnam => 5,
        OrderStatus.ArrivedAtWarehouse or OrderStatus.ReadyForPickup or OrderStatus.Shipping => 6,
        OrderStatus.Completed => 7,
        _ => 0
    };
}

/// <summary>
/// GD7-03: the seven steps a print order goes through, shown as a progress bar to the customer and to staff,
/// so both see where the order is and what comes next.
/// </summary>
public static class OrderJourney
{
    public static readonly string[] Steps =
    [
        "Gửi yêu cầu", "Duyệt thiết kế", "Xác nhận báo giá", "Thanh toán",
        "Sản xuất tại Hàn Quốc", "Vận chuyển về Việt Nam", "Nhận hàng"
    ];

    /// <summary>Index of the step in progress; Steps.Length when the order is completed; -1 when stopped.</summary>
    public static int CurrentStep(OrderStatus status) => status switch
    {
        OrderStatus.PendingReview or OrderStatus.RevisionRequired => 1,
        OrderStatus.AwaitingQuoteConfirmation => 2,
        OrderStatus.AwaitingPayment => 3,
        OrderStatus.Paid or OrderStatus.Batched or OrderStatus.InProduction => 4,
        OrderStatus.InTransitToVietnam or OrderStatus.ArrivedAtWarehouse => 5,
        OrderStatus.Shipping or OrderStatus.ReadyForPickup => 6,
        OrderStatus.Completed => Steps.Length,
        _ => -1
    };
}

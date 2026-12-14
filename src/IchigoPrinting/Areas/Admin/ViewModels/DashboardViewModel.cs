using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed record DashboardOrderStatusRow(OrderStatus Status, string Label, int Count);

public sealed record DashboardProductRow(int ProductId, string ProductName, long Quantity);

public sealed record DashboardViewModel(
    long TotalRevenue,
    int TotalOrders,
    int PaidOrders,
    long PendingDeliveryQuantity,
    int TotalCustomers,
    IReadOnlyList<DashboardOrderStatusRow> OrderStatuses,
    IReadOnlyList<DashboardProductRow> BestSellingProducts);

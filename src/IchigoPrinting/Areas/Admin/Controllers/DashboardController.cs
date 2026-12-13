using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        // Chỉ tính thanh toán thành công, đã xác minh, khớp báo giá đã xác nhận.
        // Không dựa riêng vào OrderStatus.Paid vì đơn còn chuyển qua sản xuất/giao hàng.
        var paidQuotes =
            from payment in db.Payments.AsNoTracking()
            join quote in db.Quotes.AsNoTracking() on payment.QuoteId equals quote.Id
            join order in db.Orders.AsNoTracking() on quote.OrderId equals order.Id
            where payment.Status == PaymentStatus.Succeeded
                && payment.VerifiedAt != null
                && payment.ReceivedAmount == payment.Amount
                && payment.Amount == quote.TotalAmount
                && payment.Currency == "VND"
                && payment.ReceivedCurrency == payment.Currency
                && quote.Status == QuoteStatus.Accepted
                && quote.AcceptedAt != null
                && order.Status != OrderStatus.Cancelled
            select new
            {
                QuoteId = quote.Id,
                OrderId = order.Id,
                Status = order.Status,
                payment.ReceivedAmount
            };

        // 1. Doanh thu: tiền đã nhận (bao gồm phí giao hàng, sau giảm giá).
        var totalRevenue = await paidQuotes.SumAsync(row => row.ReceivedAmount, cancellationToken) ?? 0L;
        var paidOrderCount = await paidQuotes.Select(row => row.OrderId).Distinct().CountAsync(cancellationToken);

        // 2. Số đơn theo trạng thái; giữ cả trạng thái chưa phát sinh đơn.
        var statusCounts = await db.Orders.AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Status, row => row.Count, cancellationToken);
        var orderStatuses = Enum.GetValues<OrderStatus>()
            .Select(status => new DashboardOrderStatusRow(status, StatusLabel(status),
                statusCounts.GetValueOrDefault(status)))
            .ToList();
        var totalOrders = orderStatuses.Sum(row => row.Count);

        // QuoteItems trỏ đến đúng revision được xác nhận, không cộng các revision cũ.
        var paidLines =
            from line in db.QuoteItems.AsNoTracking()
            join paid in paidQuotes on line.QuoteId equals paid.QuoteId
            join revision in db.OrderItemRevisions.AsNoTracking()
                on line.OrderItemRevisionId equals revision.Id
            select new { revision.ProductId, revision.Quantity, paid.Status };

        // 3. Top 5 sản phẩm bán chạy theo số lượng đã thanh toán, không phải số dòng đơn.
        var bestSelling = await (
            from line in paidLines
            join product in db.Products.AsNoTracking() on line.ProductId equals product.Id
            group line by new { product.Id, product.Name } into productGroup
            orderby productGroup.Sum(line => (long)line.Quantity) descending, productGroup.Key.Id
            select new DashboardProductRow(productGroup.Key.Id, productGroup.Key.Name,
                productGroup.Sum(line => (long)line.Quantity)))
            .Take(5)
            .ToListAsync(cancellationToken);

        // 4. Định nghĩa tạm thời: số sản phẩm đã thanh toán nhưng chưa giao hoàn tất.
        // Bao gồm đơn đã thanh toán, đã gom, đang sản xuất, đang giao và tạm giữ.
        var pendingDeliveryQuantity = await paidLines
            .Where(line => line.Status == OrderStatus.Paid
                || line.Status == OrderStatus.Batched
                || line.Status == OrderStatus.InProduction
                || line.Status == OrderStatus.Shipping
                || line.Status == OrderStatus.OnHold)
            .SumAsync(line => (long?)line.Quantity, cancellationToken) ?? 0L;

        // 5. Tổng khách hàng đăng ký: chỉ role Customer, kể cả tài khoản bị vô hiệu hóa.
        var totalCustomers = await (
            from user in db.Users.AsNoTracking()
            join userRole in db.UserRoles.AsNoTracking() on user.Id equals userRole.UserId
            join role in db.Roles.AsNoTracking() on userRole.RoleId equals role.Id
            where role.NormalizedName == "CUSTOMER"
            select user.Id)
            .Distinct()
            .CountAsync(cancellationToken);

        return View(new DashboardViewModel(totalRevenue, totalOrders, paidOrderCount,
            pendingDeliveryQuantity, totalCustomers, orderStatuses, bestSelling));
    }

    private static string StatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.PendingReview => "Chờ kiểm duyệt",
        OrderStatus.RevisionRequired => "Yêu cầu chỉnh sửa",
        OrderStatus.AwaitingQuoteConfirmation => "Chờ xác nhận báo giá",
        OrderStatus.AwaitingPayment => "Chờ thanh toán",
        OrderStatus.Paid => "Đã thanh toán",
        OrderStatus.Batched => "Đã gom đợt",
        OrderStatus.InProduction => "Đang sản xuất",
        OrderStatus.Shipping => "Đang giao hàng",
        OrderStatus.Completed => "Hoàn thành",
        OrderStatus.Cancelled => "Đã hủy",
        OrderStatus.OnHold => "Tạm giữ",
        _ => status.ToString()
    };
}

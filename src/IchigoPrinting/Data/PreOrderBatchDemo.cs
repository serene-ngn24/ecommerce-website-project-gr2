using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

// Called only from the existing Development-only --seed-demo transaction.
internal static class PreOrderBatchDemo
{
    internal static async Task SeedAsync(AppDbContext db, DateTime now, string customerId, string staffId,
        Func<string, string, int, Task> seedSentQuote)
    {
        foreach (var code in new[] { "PO-202612", "PO-202701" })
        {
            if (!await db.PreOrderBatches.AnyAsync(b => b.BatchCode == code))
                db.PreOrderBatches.Add(new PreOrderBatch { BatchCode = code, Name = code == "PO-202612" ? "Đợt in tháng 12/2026" : "Đợt in tháng 01/2027",
                    Description = "Gom đơn in tại xưởng Hàn Quốc, hàng về kho TP.HCM khoảng 3 tuần sau khi chốt đợt.",
                    Status = BatchStatus.Open, OpenAt = now.AddDays(-1), CloseAt = now.AddDays(30),
                    CreatedAt = now, CreatedByUserId = staffId });
        }
        await db.SaveChangesAsync();

        // Dedicated fixtures; never reset existing orders or reopen a closed batch on reseed.
        foreach (var fixture in new[] { (Code: "ICH-20261120-001", Slug: "fabric-slogan", Quantity: 3, Stage: 2),
                    (Code: "ICH-20261120-002", Slug: "acrylic-keychain", Quantity: 2, Stage: 0),
                    (Code: "ICH-20261121-001", Slug: "fabric-slogan", Quantity: 1, Stage: 1) })
        {
            if (await db.Orders.AnyAsync(o => o.OrderCode == fixture.Code)) continue;
            await seedSentQuote(fixture.Code, fixture.Slug, fixture.Quantity);
            if (fixture.Stage == 0) continue;
            var order = await db.Orders.SingleAsync(o => o.OrderCode == fixture.Code);
            var quote = await db.Quotes.SingleAsync(q => q.OrderId == order.Id);
            quote.Status = QuoteStatus.Accepted; quote.AcceptedAt = now;
            order.Status = OrderStatus.AwaitingPayment; order.UpdatedAt = now;
            order.ConcurrencyToken = Guid.NewGuid().ToString("N");
            db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id,
                PreviousStatus = OrderStatus.AwaitingQuoteConfirmation, NewStatus = OrderStatus.AwaitingPayment,
                ChangedAt = now, ChangedByUserId = customerId, Note = "Khách hàng xác nhận báo giá." });
            if (fixture.Stage == 2)
            {
                db.Payments.Add(new Payment { QuoteId = quote.Id, PaymentCode = "VNP" + Guid.NewGuid().ToString("N"),
                    Provider = "VNPay", IdempotencyKey = Guid.NewGuid().ToString("N"), ReconciliationNote = "Giao dịch khởi tạo cùng dữ liệu ban đầu", Amount = quote.TotalAmount,
                    ReceivedAmount = quote.TotalAmount, Currency = "VND", ReceivedCurrency = "VND",
                    Status = PaymentStatus.Succeeded, ReconciliationStatus = ReconciliationStatus.None,
                    CreatedAt = now, PaidAt = now, VerifiedAt = now });
                order.Status = OrderStatus.Paid;
                db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id,
                    PreviousStatus = OrderStatus.AwaitingPayment, NewStatus = OrderStatus.Paid,
                    ChangedAt = now.AddTicks(1), ChangedByUserId = customerId, Note = "Thanh toán thành công." });
            }
            await db.SaveChangesAsync();
        }
    }
}

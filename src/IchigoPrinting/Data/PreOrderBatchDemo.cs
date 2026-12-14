using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

// Called only from the existing Development-only --seed-demo transaction.
internal static class PreOrderBatchDemo
{
    internal static async Task SeedAsync(AppDbContext db, DateTime now, string customerId, string staffId,
        Func<string, string, int, Task> seedSentQuote)
    {
        foreach (var code in new[] { "GD512-DEMO-01", "GD512-DEMO-02" })
        {
            if (!await db.PreOrderBatches.AnyAsync(b => b.BatchCode == code))
                db.PreOrderBatches.Add(new PreOrderBatch { BatchCode = code, Name = $"Đợt kiểm thử {code}",
                    Description = "Dữ liệu mô phỏng GD5-12, không gửi xưởng thực tế.",
                    Status = BatchStatus.Open, OpenAt = now.AddDays(-1), CloseAt = now.AddDays(30),
                    CreatedAt = now, CreatedByUserId = staffId });
        }
        await db.SaveChangesAsync();

        // Dedicated fixtures; never reset existing orders or reopen a closed batch on reseed.
        foreach (var fixture in new[] { (Code: "ICH-DEMO-B001", Slug: "fabric-slogan", Quantity: 3, Stage: 2),
                    (Code: "ICH-DEMO-B002", Slug: "acrylic-keychain", Quantity: 2, Stage: 0),
                    (Code: "ICH-DEMO-B003", Slug: "fabric-slogan", Quantity: 1, Stage: 1) })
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
                ChangedAt = now, ChangedByUserId = customerId, Note = "GD5-12: khách demo xác nhận báo giá." });
            if (fixture.Stage == 2)
            {
                db.Payments.Add(new Payment { QuoteId = quote.Id, PaymentCode = "SIM-GD512-B001",
                    Provider = "Simulation", IdempotencyKey = "gd512-demo-b001", Amount = quote.TotalAmount,
                    ReceivedAmount = quote.TotalAmount, Currency = "VND", ReceivedCurrency = "VND",
                    Status = PaymentStatus.Succeeded, ReconciliationStatus = ReconciliationStatus.None,
                    CreatedAt = now, PaidAt = now, VerifiedAt = now });
                order.Status = OrderStatus.Paid;
                db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id,
                    PreviousStatus = OrderStatus.AwaitingPayment, NewStatus = OrderStatus.Paid,
                    ChangedAt = now.AddTicks(1), ChangedByUserId = customerId, Note = "GD5-12: thanh toán mô phỏng thành công." });
            }
            await db.SaveChangesAsync();
        }
    }
}

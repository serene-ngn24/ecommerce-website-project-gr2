using IchigoPrinting.Data;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

public sealed partial class CustomerOrders
{
    public Task<int?> FindOrderIdForQuoteAsync(string userId, int quoteId, CancellationToken ct) =>
        (from quote in db.Quotes
         join order in db.Orders on quote.OrderId equals order.Id
         where quote.Id == quoteId && order.UserId == userId
         select (int?)order.Id).SingleOrDefaultAsync(ct);
}

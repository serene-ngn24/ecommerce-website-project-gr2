using System.Globalization;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

// GD5-01: the home page shows the pre-order batch that is open now and the public vouchers that can be used now,
// read from the database instead of fixed text.
public sealed record HomeBatch(string Name, DateTime CloseAt);
public sealed record HomeVoucher(string Code, string Name, string Benefit, long MinimumOrderAmount, DateTime EndAt);
public sealed record HomeHighlight(HomeBatch? Batch, IReadOnlyList<HomeVoucher> Vouchers);

public sealed class HomeHighlights(AppDbContext db, TimeProvider clock)
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    public async Task<HomeHighlight> GetAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var batch = await db.PreOrderBatches.AsNoTracking()
            .Where(item => item.Status == BatchStatus.Open && item.OpenAt <= now && item.CloseAt > now)
            .OrderBy(item => item.CloseAt)
            .Select(item => new HomeBatch(item.Name, item.CloseAt)).FirstOrDefaultAsync(ct);
        var vouchers = await db.Vouchers.AsNoTracking()
            .Where(item => item.IsActive && item.IsPublic && item.StartAt <= now && item.EndAt > now)
            .OrderBy(item => item.EndAt).Take(3).ToListAsync(ct);
        return new(batch, vouchers.Select(item => new HomeVoucher(item.Code, item.Name, Benefit(item),
            item.MinimumOrderAmount, item.EndAt)).ToList());
    }

    private static string Benefit(Voucher voucher) => voucher.DiscountType == DiscountType.Percentage
        ? $"Giảm {voucher.DiscountValue}%" + (voucher.MaximumDiscountAmount is long cap ? $", tối đa {cap.ToString("N0", Vi)} ₫" : "")
        : $"Giảm {voucher.DiscountValue.ToString("N0", Vi)} ₫";
}

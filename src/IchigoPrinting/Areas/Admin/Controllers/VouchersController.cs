using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class VouchersController(AppDbContext db, TimeProvider clock, QuoteVouchers quoteVouchers) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var vouchers = await db.Vouchers.AsNoTracking()
            .OrderByDescending(voucher => voucher.CreatedAt).ThenByDescending(voucher => voucher.Id)
            .ToListAsync(cancellationToken);
        var usage = await quoteVouchers.CountUsageAsync(cancellationToken);
        return View(new AdminVoucherList(vouchers, clock.GetUtcNow().UtcDateTime, usage));
    }

    [HttpGet]
    public IActionResult Create() => View("Edit", new VoucherEditor(null, new VoucherForm()));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var voucher = await db.Vouchers.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (voucher is null)
        {
            return NotFound();
        }

        return View(new VoucherEditor(id, new VoucherForm
        {
            Code = voucher.Code,
            Name = voucher.Name,
            Description = voucher.Description,
            DiscountType = voucher.DiscountType,
            DiscountValue = voucher.DiscountValue,
            MinimumOrderAmount = voucher.MinimumOrderAmount,
            MaximumDiscountAmount = voucher.MaximumDiscountAmount,
            UsageLimit = voucher.UsageLimit,
            PerUserLimit = voucher.PerUserLimit,
            StartAt = voucher.StartAt,
            EndAt = voucher.EndAt,
            IsPublic = voucher.IsPublic,
            IsActive = voucher.IsActive
        }));
    }

    [HttpPost]
    public async Task<IActionResult> Save(int? id, [Bind(Prefix = "Form")] VoucherForm form,
        CancellationToken cancellationToken)
    {
        var voucher = id is int voucherId
            ? await db.Vouchers.SingleOrDefaultAsync(item => item.Id == voucherId, cancellationToken)
            : null;
        if (id.HasValue && voucher is null)
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View("Edit", new VoucherEditor(id, form));
        }

        var code = form.Code.Trim().ToUpperInvariant();
        var name = form.Name.Trim();
        if (await db.Vouchers.AnyAsync(item => item.Code == code && item.Id != id, cancellationToken))
        {
            ModelState.AddModelError("Form.Code", "Mã voucher đã tồn tại.");
            return View("Edit", new VoucherEditor(id, form));
        }

        var now = clock.GetUtcNow().UtcDateTime;
        if (voucher is null)
        {
            voucher = new Voucher { Code = code, Name = name, CreatedAt = now };
            db.Vouchers.Add(voucher);
        }
        else
        {
            voucher.Code = code;
            voucher.Name = name;
            voucher.UpdatedAt = now;
        }

        voucher.Description = form.Description?.Trim();
        voucher.DiscountType = form.DiscountType;
        voucher.DiscountValue = form.DiscountValue!.Value;
        voucher.MinimumOrderAmount = form.MinimumOrderAmount!.Value;
        voucher.MaximumDiscountAmount = form.MaximumDiscountAmount;
        voucher.UsageLimit = form.UsageLimit;
        voucher.PerUserLimit = form.PerUserLimit;
        voucher.StartAt = DateTime.SpecifyKind(form.StartAt!.Value, DateTimeKind.Utc);
        voucher.EndAt = DateTime.SpecifyKind(form.EndAt!.Value, DateTimeKind.Utc);
        voucher.IsPublic = form.IsPublic;
        voucher.IsActive = form.IsActive;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            ModelState.AddModelError("Form.Code", "Mã voucher đã tồn tại.");
            return View("Edit", new VoucherEditor(id, form));
        }

        TempData["Notice"] = "Đã lưu voucher.";
        return RedirectToAction(nameof(Index));
    }
}

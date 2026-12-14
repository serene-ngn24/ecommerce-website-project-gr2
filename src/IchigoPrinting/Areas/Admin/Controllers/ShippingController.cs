using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

public sealed class ShippingSettingsForm
{
    public bool PickupEnabled { get; set; }
    [Required(ErrorMessage = "Nhập địa chỉ cửa hàng."), StringLength(300)] public string PickupAddress { get; set; } = "";
    [Required(ErrorMessage = "Nhập giờ nhận hàng."), StringLength(200)] public string PickupHours { get; set; } = "";
    [Range(0, 1_000_000, ErrorMessage = "Phí dự phòng từ 0 đến 1.000.000 ₫.")] public long FallbackInnerFee { get; set; }
    [Range(0, 1_000_000, ErrorMessage = "Phí dự phòng từ 0 đến 1.000.000 ₫.")] public long FallbackOuterFee { get; set; }
    public List<int> InnerWardIds { get; set; } = [];
}

public sealed class FreeShippingForm : IValidatableObject
{
    public int? Id { get; set; }
    [Required(ErrorMessage = "Nhập tên chương trình."), StringLength(120)] public string Name { get; set; } = "";
    [Range(0, 1_000_000_000, ErrorMessage = "Giá trị hàng tối thiểu không hợp lệ.")] public long MinimumGoodsAmount { get; set; }
    [Range(1, 1_000_000, ErrorMessage = "Mức hỗ trợ tối đa từ 1 đến 1.000.000 ₫, hoặc để trống để miễn toàn bộ phí.")]
    public long? MaximumSupport { get; set; }
    public bool InnerCityOnly { get; set; }
    [Required(ErrorMessage = "Chọn ngày bắt đầu.")] public DateTime? StartAt { get; set; }
    [Required(ErrorMessage = "Chọn ngày kết thúc.")] public DateTime? EndAt { get; set; }
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartAt is { } start && EndAt is { } end && end <= start)
            yield return new ValidationResult("Ngày kết thúc phải sau ngày bắt đầu.", [nameof(EndAt)]);
    }
}

public sealed record AdminShippingPage(ShippingSettingsForm Settings, IReadOnlyList<GhnPlace>? CityWards,
    IReadOnlyList<FreeShippingProgram> Programs, FreeShippingForm Program, DateTime UtcNow, bool CarrierConfigured);

// F32: delivery settings. Store pickup, the inner city scope, fallback fees when GHN is down, free shipping programs.
[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class ShippingController(AppDbContext db, ShippingPricing pricing, GhnShipping carrier, TimeProvider clock) : Controller
{
    // Dates on the form are Vietnam calendar days; programs run from 00:00 of the start day to 00:00 after the end day.
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    [HttpGet]
    public async Task<IActionResult> Index(int? edit, CancellationToken ct)
    {
        var program = edit is int id ? await db.FreeShippingPrograms.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct) : null;
        return View(await PageAsync(null, program is null ? null : ToForm(program), ct));
    }

    [HttpPost]
    public async Task<IActionResult> Settings([Bind(Prefix = "Settings")] ShippingSettingsForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Index", await PageAsync(form, null, ct));
        var settings = await pricing.SettingsAsync(ct);
        settings.PickupEnabled = form.PickupEnabled;
        settings.PickupAddress = form.PickupAddress.Trim();
        settings.PickupHours = form.PickupHours.Trim();
        settings.FallbackInnerFee = form.FallbackInnerFee;
        settings.FallbackOuterFee = form.FallbackOuterFee;
        // Only ids that are wards of the city in GHN data are kept; an empty list is not saved (it would mean
        // "match the default names again"), so at least one ward has to stay selected.
        var city = await pricing.CityAsync(ct);
        var wards = city is null ? null : await carrier.WardsAsync(city.Id, ct);
        if (wards is not null)
        {
            var valid = wards.Select(ward => ward.Id).ToHashSet();
            var chosen = form.InnerWardIds.Where(valid.Contains).Distinct().Order().ToList();
            if (chosen.Count == 0)
            {
                ModelState.AddModelError("Settings.InnerWardIds", "Chọn ít nhất một phường nội thành.");
                return View("Index", await PageAsync(form, null, ct));
            }
            settings.InnerWardIds = string.Join(',', chosen);
        }
        settings.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        settings.UpdatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = "Đã lưu cài đặt giao hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> SaveProgram([Bind(Prefix = "Program")] FreeShippingForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Index", await PageAsync(null, form, ct));
        var now = clock.GetUtcNow().UtcDateTime;
        FreeShippingProgram program;
        if (form.Id is int id)
        {
            var existing = await db.FreeShippingPrograms.SingleOrDefaultAsync(item => item.Id == id, ct);
            if (existing is null) return NotFound();
            program = existing;
            program.Name = form.Name.Trim();
            program.UpdatedAt = now;
        }
        else
        {
            program = new FreeShippingProgram { Name = form.Name.Trim(), CreatedAt = now };
            db.FreeShippingPrograms.Add(program);
        }
        program.MinimumGoodsAmount = form.MinimumGoodsAmount;
        program.MaximumSupport = form.MaximumSupport;
        program.InnerCityOnly = form.InnerCityOnly;
        program.StartAt = DateTime.SpecifyKind(form.StartAt!.Value.Date - VietnamOffset, DateTimeKind.Utc);
        program.EndAt = DateTime.SpecifyKind(form.EndAt!.Value.Date.AddDays(1) - VietnamOffset, DateTimeKind.Utc);
        program.IsActive = form.IsActive;
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = form.Id is null ? "Đã tạo chương trình miễn phí giao hàng." : "Đã cập nhật chương trình.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleProgram(int id, CancellationToken ct)
    {
        var program = await db.FreeShippingPrograms.SingleOrDefaultAsync(item => item.Id == id, ct);
        if (program is null) return NotFound();
        program.IsActive = !program.IsActive;
        program.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = program.IsActive ? $"Đã bật chương trình {program.Name}." : $"Đã tắt chương trình {program.Name}.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<AdminShippingPage> PageAsync(ShippingSettingsForm? settingsForm, FreeShippingForm? programForm, CancellationToken ct)
    {
        var settings = await pricing.SettingsAsync(ct);
        var inner = await pricing.InnerWardIdsAsync(ct);
        var city = await pricing.CityAsync(ct);
        var wards = city is null ? null : await carrier.WardsAsync(city.Id, ct);
        settingsForm ??= new ShippingSettingsForm
        {
            PickupEnabled = settings.PickupEnabled, PickupAddress = settings.PickupAddress, PickupHours = settings.PickupHours,
            FallbackInnerFee = settings.FallbackInnerFee, FallbackOuterFee = settings.FallbackOuterFee, InnerWardIds = inner.ToList()
        };
        var programs = await db.FreeShippingPrograms.AsNoTracking().OrderByDescending(item => item.IsActive)
            .ThenByDescending(item => item.EndAt).ToListAsync(ct);
        var today = (clock.GetUtcNow().UtcDateTime + VietnamOffset).Date;
        programForm ??= new FreeShippingForm { StartAt = today, EndAt = today.AddDays(30), MinimumGoodsAmount = 300_000 };
        return new AdminShippingPage(settingsForm, wards?.OrderBy(ward => ward.Name).ToList(), programs, programForm,
            clock.GetUtcNow().UtcDateTime, carrier.IsConfigured);
    }

    private static FreeShippingForm ToForm(FreeShippingProgram program) => new()
    {
        Id = program.Id, Name = program.Name, MinimumGoodsAmount = program.MinimumGoodsAmount, MaximumSupport = program.MaximumSupport,
        InnerCityOnly = program.InnerCityOnly, IsActive = program.IsActive,
        StartAt = (program.StartAt + VietnamOffset).Date, EndAt = (program.EndAt + VietnamOffset).Date.AddDays(-1)
    };
}

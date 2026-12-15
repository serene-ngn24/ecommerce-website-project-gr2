using System.Security.Claims;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Staff.Controllers;

[Area("Staff"), Authorize(Roles = "Staff,Admin"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PreOrderBatchesController(PreOrderBatchService batches, OrderProgressService progress,
    Notifications notifications, IchigoPrinting.Data.AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) => View(await batches.ListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var model = await batches.DetailsAsync(id, ct);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Add(int id, string token, int[]? orderIds, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0 || string.IsNullOrWhiteSpace(token)) return BadRequest();
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor)) return Challenge();
        var added = (orderIds ?? []).Distinct().ToArray();
        var result = await batches.AddAsync(id, token, added, actor, ct);
        // BR10: AddAsync adds all orders or none; each added order gets its Batched email.
        if (result.Success)
            foreach (var orderId in added) await notifications.OrderStatusChangedAsync(orderId, notifications.BaseUrl(Request), ct);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public Task<IActionResult> Remove(int id, string token, int orderId, string? reason, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.RemoveAsync(id, token, orderId, reason, actor, ct));

    [HttpPost]
    public async Task<IActionResult> Create(string? code, string? name, string? description, DateTime? openAt,
        DateTime? closeAt, bool openNow, CancellationToken ct)
    {
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor)) return Challenge();
        var result = await batches.CreateAsync(code, name, description, openAt, closeAt, openNow, actor, ct);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public Task<IActionResult> Open(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, _ => batches.OpenAsync(id, token, ct));

    [HttpPost]
    public Task<IActionResult> Update(int id, string token, string? name, string? description, DateTime? closeAt, CancellationToken ct) =>
        ExecuteAsync(id, token, _ => batches.UpdateAsync(id, token, name, description, closeAt, ct));

    [HttpPost]
    public Task<IActionResult> Cancel(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, _ => batches.CancelAsync(id, token, ct));

    [HttpPost]
    public Task<IActionResult> Close(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.CloseAsync(id, token, actor, ct));

    [HttpPost]
    public Task<IActionResult> Export(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.ExportAsync(id, token, actor, ct));

    // Korea leg for the whole batch: production, shipped to Vietnam, arrived at the warehouse. Each order gets its own
    // history row, notification and email; orders not at the previous step are skipped.
    [HttpPost]
    public async Task<IActionResult> Progress(int id, IchigoPrinting.Models.OrderStatus newStatus, string? note, CancellationToken ct)
    {
        if (!ModelState.IsValid || id <= 0 || note?.Length > 1000) return BadRequest();
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor)) return Challenge();
        var before = DateTime.UtcNow.AddSeconds(-1);
        var (updated, skipped) = await progress.UpdateBatchAsync(actor, id, newStatus, note, ct);
        var changed = await db.OrderStatusHistory
            .Where(row => row.ChangedByUserId == actor && row.NewStatus == newStatus && row.ChangedAt >= before)
            .Select(row => row.OrderId).Distinct().ToListAsync(ct);
        foreach (var orderId in changed) await notifications.OrderStatusChangedAsync(orderId, notifications.BaseUrl(Request), ct);
        TempData[updated > 0 ? "Success" : "Error"] = updated > 0
            ? $"Đã cập nhật {updated} đơn; {skipped} đơn không ở bước phù hợp nên giữ nguyên."
            : "Không có đơn nào ở bước phù hợp để cập nhật.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> ExecuteAsync(int id, string token, Func<string, Task<BatchResult>> action)
    {
        if (!ModelState.IsValid || id <= 0 || string.IsNullOrWhiteSpace(token)) return BadRequest();
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actor)) return Challenge();
        var result = await action(actor);
        if (result.Success && result.Csv is not null)
            return File(result.Csv, "text/csv; charset=utf-8", result.FileName ?? "preorder.csv");
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}

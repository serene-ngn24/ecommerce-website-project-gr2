using System.Security.Claims;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Staff.Controllers;

[Area("Staff"), Authorize(Roles = "Staff,Admin"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PreOrderBatchesController(PreOrderBatchService batches) : Controller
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
    public Task<IActionResult> Add(int id, string token, int[]? orderIds, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.AddAsync(id, token, orderIds ?? [], actor, ct));

    [HttpPost]
    public Task<IActionResult> Remove(int id, string token, int orderId, string? reason, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.RemoveAsync(id, token, orderId, reason, actor, ct));

    [HttpPost]
    public Task<IActionResult> Close(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.CloseAsync(id, token, actor, ct));

    [HttpPost]
    public Task<IActionResult> Export(int id, string token, CancellationToken ct) =>
        ExecuteAsync(id, token, actor => batches.ExportAsync(id, token, actor, ct));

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

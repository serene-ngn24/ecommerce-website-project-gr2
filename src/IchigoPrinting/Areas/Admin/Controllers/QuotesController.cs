using System.Security.Claims;
using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin,Staff"), AutoValidateAntiforgeryToken]
public sealed class QuotesController(QuotationService quotations) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await quotations.GetOrdersAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var editor = await quotations.GetEditorAsync(id, ct);
        if (editor is null) return NotFound();
        return View(new QuoteSavePage(editor, CreateForm(editor), editor.CurrentQuoteId is null));
    }

    [HttpPost]
    public async Task<IActionResult> Save(int id, QuoteSaveForm form, CancellationToken ct)
    {
        var editor = await quotations.GetEditorAsync(id, ct);
        if (editor is null) return NotFound();
        if (!ModelState.IsValid)
        {
            EnsureEditorLines(form, editor);
            return View("Edit", new QuoteSavePage(editor, form, editor.CurrentQuoteId is null));
        }

        var result = await quotations.SaveAndSendAsync(
            id, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", form, ct);
        if (result == QuoteSaveStatus.Success)
        {
            TempData["Notice"] = "Đã tạo và gửi báo giá mới.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(string.Empty, Describe(result));
        return View("Edit", new QuoteSavePage(editor, form, editor.CurrentQuoteId is null));
    }

    private static QuoteSaveForm CreateForm(QuoteEditorData editor) => new()
    {
        ExpectedQuoteId = editor.CurrentQuoteId,
        RecipientName = editor.RecipientName,
        PhoneNumber = editor.PhoneNumber,
        ProvinceOrCity = editor.ProvinceOrCity,
        Ward = editor.Ward,
        AddressLine = editor.AddressLine,
        Lines = editor.Lines.Select(line => new QuoteSaveLine
        {
            OrderItemId = line.OrderItemId,
            UnitPrice = line.CurrentUnitPrice ?? line.ReferenceUnitPrice
        }).ToList()
    };

    private static void EnsureEditorLines(QuoteSaveForm form, QuoteEditorData editor)
    {
        form.Lines ??= [];
        while (form.Lines.Count < editor.Lines.Count)
        {
            var line = editor.Lines[form.Lines.Count];
            form.Lines.Add(new QuoteSaveLine
            {
                OrderItemId = line.OrderItemId,
                UnitPrice = line.CurrentUnitPrice ?? line.ReferenceUnitPrice
            });
        }
    }

    private static string Describe(QuoteSaveStatus status) => status switch
    {
        QuoteSaveStatus.NotFound => "Không tìm thấy đơn hàng.",
        QuoteSaveStatus.NotEligible => "Đơn hàng chưa có đầy đủ thiết kế đã được duyệt để báo giá.",
        QuoteSaveStatus.InvalidInput => "Dữ liệu báo giá không hợp lệ.",
        QuoteSaveStatus.MissingShippingSnapshot => "Đơn hàng thiếu snapshot phí giao hàng; không thể gửi báo giá.",
        QuoteSaveStatus.ShippingAddressUnresolved => "Không xác định được phí cho địa chỉ giao hàng mới.",
        QuoteSaveStatus.InvalidVoucher => "Voucher yêu cầu không còn hợp lệ; báo giá chưa được gửi.",
        QuoteSaveStatus.PendingPayment => "Đơn đã có giao dịch thanh toán cần xử lý; không thể tạo phiên bản mới.",
        QuoteSaveStatus.Conflict => "Đơn hàng vừa được cập nhật hoặc có xung đột dữ liệu. Hãy tải lại trang.",
        _ => "Không thể tạo báo giá."
    };
}

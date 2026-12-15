using System.Security.Claims;
using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin,Staff"), AutoValidateAntiforgeryToken]
public sealed class QuotesController(QuotationService quotations, Notifications notifications) : Controller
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
            // F36: tell the customer a quote is waiting for confirmation.
            await notifications.QuoteSentAsync(id, notifications.BaseUrl(Request), ct);
            TempData["Notice"] = "Đã gửi báo giá cho khách. Đơn chuyển sang chờ khách xác nhận.";
            // Back to the order the staff member was working on, not to a list in another area.
            return RedirectToAction("Details", "Orders", new { area = "Staff", id });
        }

        ModelState.AddModelError(string.Empty, Describe(result));
        EnsureEditorLines(form, editor);
        return View("Edit", new QuoteSavePage(editor, form, editor.CurrentQuoteId is null));
    }

    private static QuoteSaveForm CreateForm(QuoteEditorData editor) => new()
    {
        ExpectedQuoteId = editor.CurrentQuoteId,
        InternationalShippingAmount = editor.CurrentShipping ?? editor.SuggestedShipping,
        ImportDutyAmount = editor.CurrentDuty ?? editor.SuggestedDutyWithOrigin,
        HasOriginCertificate = editor.CurrentHasOrigin,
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
        QuoteSaveStatus.MissingShippingSnapshot => "Đơn hàng chưa có phí giao hàng. Hãy cập nhật thông tin nhận hàng trên trang đơn rồi gửi lại báo giá.",
        QuoteSaveStatus.InvalidVoucher => "Mã giảm giá khách chọn không còn dùng được; báo giá chưa được gửi.",
        QuoteSaveStatus.PendingPayment => "Đơn đã có giao dịch thanh toán cần xử lý; không thể tạo phiên bản mới.",
        QuoteSaveStatus.Conflict => "Đơn hàng vừa được cập nhật hoặc có xung đột dữ liệu. Hãy tải lại trang.",
        _ => "Không thể tạo báo giá."
    };
}

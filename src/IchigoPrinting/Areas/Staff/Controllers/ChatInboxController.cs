using IchigoPrinting.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Staff.Controllers;

[Area("Staff"), Authorize(Roles = "Staff,Admin"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ChatInboxController(ChatAccess access, ChatService chat, IAntiforgery antiforgery) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return await StaffAsync() is null ? StatusCode(403) : View();
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var staff = await StaffAsync();
        return staff is null ? StatusCode(403) : Ok(new { staff.Session, Threads = await chat.InboxAsync(staff, ct),
            Token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }

    [HttpGet]
    public async Task<IActionResult> Thread(long id, long after, CancellationToken ct)
    {
        var staff = await StaffAsync();
        if (staff is null) return StatusCode(403);
        var page = await chat.StaffPageAsync(staff, id, after, ct);
        return page is null ? NotFound() : Ok(page);
    }

    [HttpGet]
    public async Task<IActionResult> Image(long id, CancellationToken ct)
    {
        var staff = await StaffAsync();
        if (staff is null) return StatusCode(403);
        var image = await chat.ImageAsync(staff, id, ct);
        if (image is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Bytes, image.MediaType);
    }

    [HttpPost, RequestSizeLimit(16384)]
    public Task<IActionResult> Send(long id, [FromBody] ChatDraft? draft, CancellationToken ct) =>
        WriteAsync(staff => !ModelState.IsValid || draft is null
            ? Task.FromResult(new ChatAction(400, "Tin nhắn không hợp lệ."))
            : chat.SendAsync(staff, id, draft, ct));

    [HttpPost, RequestSizeLimit(ChatImages.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ChatImages.MaxBytes, ValueLengthLimit = 4096)]
    public Task<IActionResult> SendImage(long id, [FromForm] Guid clientMessageId, [FromForm] string? text,
        [FromForm] IFormFile? image, CancellationToken ct) => WriteAsync(async staff =>
    {
        if (!ModelState.IsValid) return new ChatAction(400, "Tin nhắn không hợp lệ.");
        var normalized = await ChatImages.NormalizeAsync(image, ct);
        return normalized is null ? new ChatAction(400, "Chọn ảnh JPG hoặc PNG hợp lệ, tối đa 5 MB và 16 megapixel.")
            : await chat.SendAsync(staff, id, new ChatDraft(clientMessageId, text, null), ct, normalized);
    });

    [HttpPost]
    public Task<IActionResult> Claim(long id, CancellationToken ct) => WriteAsync(staff => chat.ClaimAsync(staff, id, ct));

    [HttpPost]
    public Task<IActionResult> Resolve(long id, CancellationToken ct) => WriteAsync(staff => chat.ResolveAsync(staff, id, ct));

    [HttpPost]
    public Task<IActionResult> Release(long id, CancellationToken ct) => WriteAsync(staff => chat.ReleaseAsync(staff, id, ct));

    [HttpPost]
    public Task<IActionResult> Read(long id, long through, CancellationToken ct) =>
        WriteAsync(_ => chat.MarkReadAsync(id, through, ct));

    private async Task<IActionResult> WriteAsync(Func<ChatActor, Task<ChatAction>> operation)
    {
        var staff = await StaffAsync();
        if (staff is null) return StatusCode(403);
        if (Request.Headers["X-Chat-Session"] != staff.Session)
            return Conflict(new { error = "Tài khoản đã đổi. Hãy mở lại hộp thư." });
        var result = await operation(staff);
        return StatusCode(result.Status, result);
    }

    private async Task<ChatActor?> StaffAsync() =>
        await access.IdentifyAsync(HttpContext) is { IsStaff: true } actor ? actor : null;
}

using IchigoPrinting.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

[AllowAnonymous, Route("chat"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[AutoValidateAntiforgeryToken]
public sealed class ChatController(ChatAccess access, ChatService chat, IAntiforgery antiforgery) : Controller
{
    [HttpGet("state")]
    public async Task<IActionResult> State(long after, CancellationToken ct)
    {
        var actor = await access.IdentifyAsync(HttpContext, startGuest: true);
        if (actor is null || actor.IsStaff) return StatusCode(403);
        return Ok(new { Page = await chat.CustomerPageAsync(actor, after, ct),
            Token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });
    }

    // Does not start a guest session: a visitor who never opened the chat gets an empty answer.
    [HttpGet("unread")]
    public async Task<IActionResult> Unread(long after, CancellationToken ct)
    {
        var actor = await access.IdentifyAsync(HttpContext);
        if (actor is null || actor.IsStaff) return Ok(new ChatUnread(false, 0, 0));
        return Ok(await chat.CustomerUnreadAsync(actor, Math.Max(0, after), ct));
    }

    [HttpPost("send"), RequestSizeLimit(16384)]
    public Task<IActionResult> Send([FromBody] ChatDraft? draft, CancellationToken ct) => WriteAsync(draft, null, ct);

    [HttpPost("send-image"), RequestSizeLimit(ChatImages.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ChatImages.MaxBytes, ValueLengthLimit = 4096)]
    public Task<IActionResult> SendImage([FromForm] Guid clientMessageId, [FromForm] string? text,
        [FromForm] string? productSlug, [FromForm] int? productOptionId, [FromForm] IFormFile? image, CancellationToken ct) =>
        WriteAsync(new ChatDraft(clientMessageId, text, productSlug, productOptionId), image, ct, requiresImage: true);

    [HttpGet("image/{id:long}")]
    public async Task<IActionResult> Image(long id, CancellationToken ct)
    {
        var actor = await access.IdentifyAsync(HttpContext);
        if (actor is null || actor.IsStaff) return NotFound();
        var image = await chat.ImageAsync(actor, id, ct);
        if (image is null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Bytes, image.MediaType);
    }

    private async Task<IActionResult> WriteAsync(ChatDraft? draft, IFormFile? file, CancellationToken ct, bool requiresImage = false)
    {
        var actor = await access.IdentifyAsync(HttpContext);
        if (actor is null || actor.IsStaff) return StatusCode(403);
        if (Request.Headers["X-Chat-Session"] != actor.Session)
            return Conflict(new { error = "Vui lòng mở lại khung chat rồi gửi lại tin nhắn." });
        if (!ModelState.IsValid || draft is null) return BadRequest();
        var image = requiresImage ? await ChatImages.NormalizeAsync(file, ct) : null;
        if (requiresImage && image is null) return BadRequest(new { error = "Chọn ảnh JPG hoặc PNG hợp lệ, tối đa 5 MB và 16 megapixel." });
        var result = await chat.SendAsync(actor, null, draft, ct, image);
        return StatusCode(result.Status, result);
    }
}

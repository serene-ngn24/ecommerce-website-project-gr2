using System.Security.Claims;
using IchigoPrinting.Data;
using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Controllers;

[Authorize]
public sealed class DesignFilesController(AppDbContext db, DesignStorage storage) : Controller
{
    [HttpGet("DesignFiles/Download/{id:int}")]
    [HttpGet("DesignFiles/{id:int}")]
    public async Task<IActionResult> Download(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var file = await db.DesignFiles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, ct);
        if (file is null) return NotFound();
        var privileged = User.IsInRole("Staff") || User.IsInRole("Admin");
        var ownedCart = file.CartItemId is int cartId && User.IsInRole("Customer") &&
            await db.CartItems.AnyAsync(item => item.Id == cartId && item.UserId == userId, ct);
        var ownedOrder = file.OrderItemRevisionId is int revisionId &&
            (privileged || User.IsInRole("Customer") && await db.OrderItemRevisions
                .AnyAsync(revision => revision.Id == revisionId &&
                    db.OrderItems.Any(item => item.Id == revision.OrderItemId &&
                        db.Orders.Any(order => order.Id == item.OrderId && order.UserId == userId)), ct));
        if (!ownedCart && !ownedOrder) return NotFound();
        var path = storage.ResolvePath(file.StorageKey);
        if (path is null || !System.IO.File.Exists(path)) return NotFound();
        if (!await storage.VerifyAsync(file, ct)) return StatusCode(StatusCodes.Status409Conflict);
        // File khách tải lên là dữ liệu không tin cậy: không cho trình duyệt đoán kiểu, không chạy nội dung nhúng.
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self'; sandbox";
        // Ảnh mở ngay trên trình duyệt. PDF luôn tải về để không chạy trong origin của website.
        return file.ContentType == "application/pdf"
            ? PhysicalFile(path, file.ContentType, file.OriginalFileName)
            : PhysicalFile(path, file.ContentType);
    }
}

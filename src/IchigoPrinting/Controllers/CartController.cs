using IchigoPrinting.Services;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using System.Security.Claims;
using System.Globalization;

namespace IchigoPrinting.Controllers;

[AutoValidateAntiforgeryToken]
public sealed class CartController(CartService cart, CartDesignService designs, AppDbContext db, IActionDescriptorCollectionProvider actions) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();

        return View(await cart.GetPageAsync(userId, HasDetails(), cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> State(CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        return Json(await Snapshot(userId, cancellationToken));
    }

    private bool HasDetails() => actions.ActionDescriptors.Items.OfType<ControllerActionDescriptor>()
            .Any(action => action.ControllerName == "Products" && action.ActionName == "Details" &&
                (!action.RouteValues.TryGetValue("area", out var area) || string.IsNullOrEmpty(area)));

    [HttpPost]
    public async Task<IActionResult> Add([FromForm] AddCartItemInput input, CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null)
        {
            if (User.Identity?.IsAuthenticated == true) return Forbid();
            var product = await db.ProductOptions.AsNoTracking()
                .Where(option => option.Id == input.ProductOptionId)
                .Select(option => new { option.Product.Slug }).SingleOrDefaultAsync(cancellationToken);
            var returnUrl = product is null ? Url.Action(nameof(Index), "Cart") :
                Url.RouteUrl("ProductDetails", new { slug = product.Slug, productOptionId = input.ProductOptionId });
            return RedirectToAction("Login", "Account", new { area = "", returnUrl });
        }
        if (!ModelState.IsValid) return CartError("Quy cách, số lượng hoặc ghi chú không hợp lệ.");

        var result = await cart.AddAsync(userId, input, cancellationToken);
        if (result.Status == CartChangeStatus.Success)
        {
            TempData["CartNotice"] = "Đã thêm yêu cầu in vào giỏ hàng.";
            TempData["NewCartItemId"] = result.CartItemId;
            return RedirectToAction(nameof(Index));
        }
        return CartError(result.Status switch
        {
            CartChangeStatus.Unavailable => "Sản phẩm hoặc quy cách hiện không còn nhận đặt in.",
            CartChangeStatus.NotFound => "Không tìm thấy quy cách đã chọn.",
            _ => "Số lượng hoặc thông tin gửi lên không hợp lệ."
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateQuantity([FromForm] UpdateCartQuantityInput input,
        CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        if (!ModelState.IsValid) return await ChangeError("Số lượng hoặc phiên bản giỏ hàng không hợp lệ.", userId, cancellationToken);
        var result = await cart.UpdateQuantityAsync(userId, input.CartItemId, input.Quantity,
            input.ConcurrencyToken, cancellationToken);
        return await ChangeResult(result, "Đã cập nhật số lượng.", userId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> Remove([FromForm] RemoveCartItemInput input,
        CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        if (!ModelState.IsValid) return await ChangeError("Dòng giỏ hàng hoặc phiên bản không hợp lệ.", userId, cancellationToken);
        var result = await cart.RemoveAsync(userId, input.CartItemId, input.ConcurrencyToken, cancellationToken);
        return await ChangeResult(result, "Đã xóa sản phẩm khỏi giỏ hàng.", userId, cancellationToken);
    }

    [HttpPost, RequestSizeLimit(DesignStorage.MaximumFileBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] int cartItemId, [FromForm] PrintSide side,
        [FromForm] string concurrencyToken, [FromForm] IFormFile? file, CancellationToken ct)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();
        var result = await designs.UploadAsync(userId, cartItemId, side, concurrencyToken, file, ct);
        if (result.Status == DesignUploadStatus.NotFound) return NotFound();
        TempData[result.Status == DesignUploadStatus.Saved ? "CartNotice" : "CartError"] =
            result.Status == DesignUploadStatus.Saved ? "Đã lưu file thiết kế." :
            result.Message ?? "Không thể lưu file. Tải lại giỏ và thử tiếp.";
        return RedirectToAction(nameof(Index));
    }

    private string? CustomerId() => User.Identity?.IsAuthenticated == true && User.IsInRole("Customer")
        ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    private IActionResult AccessDenied() => User.Identity?.IsAuthenticated == true
        ? StatusCode(StatusCodes.Status403Forbidden)
        : Challenge();

    private bool IsAjax => Request.Headers.XRequestedWith == "XMLHttpRequest";

    private async Task<object> Snapshot(string userId, CancellationToken cancellationToken)
    {
        var page = await cart.GetPageAsync(userId, HasDetails(), cancellationToken);
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        return new
        {
            items = page.Items.Select(item => new { id = item.Id, quantity = item.Quantity,
                token = item.ConcurrencyToken, lineTotal = $"{item.LineTotal.ToString("N0", vi)} ₫",
                unitPrice = $"{item.CurrentUnitPrice.ToString("N0", vi)} ₫", available = item.IsAvailable }),
            subtotal = $"{page.Subtotal.ToString("N0", vi)} ₫", totalQuantity = page.TotalQuantity,
            count = page.Items.Count,
            canCheckout = page.Items.Count > 0 && page.Items.All(item => item.IsAvailable &&
                item.DesignFiles.Any(file => file.Side == IchigoPrinting.Models.PrintSide.Front) &&
                (item.PrintSides == 1 || item.DesignFiles.Any(file => file.Side == IchigoPrinting.Models.PrintSide.Back)))
        };
    }

    private async Task<IActionResult> ChangeResult(CartChangeResult result, string success,
        string userId, CancellationToken cancellationToken)
    {
        if (result.Status == CartChangeStatus.NotFound && !IsAjax) return NotFound();
        if (result.Status == CartChangeStatus.Success)
        {
            if (IsAjax) return Json(new { ok = true, message = success,
                state = await Snapshot(userId, cancellationToken) });
            TempData["CartNotice"] = success;
            return RedirectToAction(nameof(Index));
        }
        var message = result.Status switch
        {
            CartChangeStatus.Conflict => "Giỏ hàng đã được thay đổi ở nơi khác. Hãy kiểm tra lại trước khi tiếp tục.",
            CartChangeStatus.Unavailable => "Quy cách này hiện không còn nhận đặt in.",
            CartChangeStatus.NotFound => "Dòng giỏ hàng không còn tồn tại.",
            _ => "Dữ liệu giỏ hàng không hợp lệ."
        };
        return await ChangeError(message, userId, cancellationToken);
    }

    private async Task<IActionResult> ChangeError(string message, string userId, CancellationToken cancellationToken)
    {
        if (IsAjax) return StatusCode(StatusCodes.Status409Conflict,
            new { ok = false, message, state = await Snapshot(userId, cancellationToken) });
        return CartError(message);
    }

    private IActionResult CartError(string message)
    {
        TempData["CartError"] = message;
        return RedirectToAction(nameof(Index));
    }
}

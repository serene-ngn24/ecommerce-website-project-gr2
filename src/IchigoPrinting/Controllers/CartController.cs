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
public sealed class CartController(CartService cart, CartDesignService designs, CartAddRegistry addRegistry, AppDbContext db, IActionDescriptorCollectionProvider actions) : Controller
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

    [HttpPost, RequestSizeLimit(2 * DesignStorage.MaximumFileBytes + 1024 * 1024)]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("order-write")]
    public async Task<IActionResult> Add([FromForm] AddCartItemInput input,
        [FromForm] IFormFile? frontFile, [FromForm] IFormFile? backFile,
        [FromForm] Guid? addRequestId, CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null)
        {
            if (User.Identity?.IsAuthenticated == true) return Forbid();
            var product = await db.ProductOptions.AsNoTracking()
                .Where(option => option.Id == input.ProductOptionId)
                .Select(option => new { option.Product.Slug }).SingleOrDefaultAsync(cancellationToken);
            var returnUrl = IsAjax ? Url.Action("Index", "Products") :
                product is null ? Url.Action(nameof(Index), "Cart") :
                Url.RouteUrl("ProductDetails", new { slug = product.Slug, productOptionId = input.ProductOptionId,
                    designsLost = frontFile is not null || backFile is not null ? 1 : (int?)null });
            var loginUrl = Url.Action("Login", "Account", new { area = "", returnUrl });
            return IsAjax ? Unauthorized(new { ok = false, message = "Đăng nhập để thêm vào giỏ.", loginUrl }) :
                Redirect(loginUrl!);
        }
        if (!ModelState.IsValid)
            return await AddError("Quy cách, số lượng hoặc ghi chú không hợp lệ.", userId, cancellationToken);

        var sides = await db.ProductOptions.AsNoTracking().Where(option => option.Id == input.ProductOptionId)
            .Select(option => option.PrintSides).SingleOrDefaultAsync(cancellationToken);
        if (backFile is not null && sides != 2)
            return await AddError("Quy cách một mặt không nhận file mặt sau.", userId, cancellationToken);

        var outcome = addRequestId is Guid requestId && requestId != Guid.Empty
            ? await addRegistry.RunAsync(userId, requestId,
                () => AddWithFiles(userId, input, frontFile, backFile, cancellationToken))
            : await AddWithFiles(userId, input, frontFile, backFile, cancellationToken);
        if (outcome.Result.Status == CartChangeStatus.Success)
        {
            var message = outcome.Message ?? (outcome.HadFiles && outcome.AllFilesSaved
                ? "Đã thêm yêu cầu in. Thiết kế đã tải lên."
                : "Đã thêm yêu cầu in vào giỏ hàng.");
            if (IsAjax) return Json(new { ok = true, message, cartItemId = outcome.Result.CartItemId,
                state = await Snapshot(userId, cancellationToken) });
            TempData["CartNotice"] = message;
            if (outcome.HadFiles && !outcome.AllFilesSaved)
                TempData["CartError"] = "Thiết kế chưa tải đủ. Bạn có thể bổ sung lại trong giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
        return await AddError(outcome.Result.Status switch
        {
            CartChangeStatus.Unavailable => "Sản phẩm hoặc quy cách hiện không còn nhận đặt in.",
            CartChangeStatus.NotFound => "Không tìm thấy quy cách đã chọn.",
            _ => "Số lượng hoặc thông tin gửi lên không hợp lệ."
        }, userId, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> AddRecommended([FromForm] List<int> productOptionIds,
        CancellationToken cancellationToken)
    {
        var userId = CustomerId();
        if (userId is null) return AccessDenied();

        var result = await cart.AddRecommendedAsync(userId, productOptionIds, cancellationToken);
        return await ChangeResult(result, "Đã thêm sản phẩm được đề xuất vào giỏ hàng.", userId, cancellationToken);
    }

    private async Task<CartAddOutcome> AddWithFiles(string userId, AddCartItemInput input,
        IFormFile? frontFile, IFormFile? backFile, CancellationToken ct)
    {
        var result = await cart.AddAsync(userId, input, ct);
        if (result.Status != CartChangeStatus.Success || result.CartItemId is not int cartItemId)
            return new(result);
        var selected = new[] { (Side: PrintSide.Front, File: frontFile),
            (Side: PrintSide.Back, File: backFile) }.Where(item => item.File is not null).ToArray();
        if (selected.Length == 0) return new(result);
        var errors = new List<string>();
        foreach (var (side, file) in selected)
        {
            var token = await db.CartItems.AsNoTracking().Where(item => item.Id == cartItemId && item.UserId == userId)
                .Select(item => item.ConcurrencyToken).SingleAsync(ct);
            var uploaded = await designs.UploadAsync(userId, cartItemId, side, token, file, ct);
            if (uploaded.Status != DesignUploadStatus.Saved)
                errors.Add((side == PrintSide.Front ? "Mặt trước" : "Mặt sau") + ": " +
                    (uploaded.Message ?? "Không thể tải file."));
        }
        return new(result, errors.Count == 0 ? null :
            "Đã thêm yêu cầu in. " + string.Join(" ", errors), true, errors.Count == 0);
    }

    private async Task<IActionResult> AddError(string message, string userId, CancellationToken ct)
    {
        if (IsAjax) return BadRequest(new { ok = false, message, state = await Snapshot(userId, ct) });
        return CartError(message);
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
        var message = result.Status == DesignUploadStatus.Saved ? "Đã tải thiết kế lên." :
            result.Message ?? "Không thể tải file. Kiểm tra giỏ hàng và thử lại.";
        if (IsAjax)
        {
            var status = result.Status switch
            {
                DesignUploadStatus.Saved => StatusCodes.Status200OK,
                DesignUploadStatus.NotFound => StatusCodes.Status404NotFound,
                DesignUploadStatus.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            return StatusCode(status, new { ok = result.Status == DesignUploadStatus.Saved, message,
                state = await Snapshot(userId, ct) });
        }
        if (result.Status == DesignUploadStatus.NotFound) return NotFound();
        TempData.Remove("CartNotice");
        TempData[result.Status == DesignUploadStatus.Saved ? "CartNotice" : "CartError"] = message;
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
            items = page.Items.Select(item => new { id = item.Id, productId = item.ProductId,
                optionId = item.ProductOptionId, quantity = item.Quantity, token = item.ConcurrencyToken,
                hasDesign = item.DesignFiles.Count > 0, hasNote = !string.IsNullOrWhiteSpace(item.CustomerNote),
                printSides = item.PrintSides, designCount = item.DesignFiles.Select(file => file.Side).Distinct().Count(),
                lineTotal = $"{item.LineTotal.ToString("N0", vi)} ₫",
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

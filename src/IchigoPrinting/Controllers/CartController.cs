using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace IchigoPrinting.Controllers;

public sealed class CartController(ProductCatalog catalog, CustomerCart cart, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    [Authorize(Roles = "Customer")]
    public IActionResult Index()
    {
        if (Request.Query["preview"] == "1" && BlogPreview.Allowed(HttpContext, environment)) BlogPreview.Enable(this);
        return View();
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Catalog([FromQuery] int[] optionIds, [FromQuery] int[] legacyIds, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        return Ok(await catalog.GetCartAsync(optionIds, legacyIds, ct));
    }

    [HttpGet, Authorize(Roles = "Customer"), ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Lines(CancellationToken ct)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        var items = await cart.ListAsync(userId, ct);
        return Ok(items.Select(item => new { id = item.Id, item.ProductOptionId, item.Quantity, item.ConcurrencyToken }));
    }

    [HttpPost, Authorize(Roles = "Customer"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([FromBody] CartAddRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        return CartResult(await cart.AddAsync(userId, request.ProductOptionId, request.Quantity, ct));
    }

    [HttpPost, Authorize(Roles = "Customer"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Change([FromBody] CartChangeRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid) return BadRequest();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) return Challenge();
        return CartResult(await cart.SetQuantityAsync(userId, request.Id, request.Quantity, request.ConcurrencyToken, ct));
    }

    private IActionResult CartResult(CartMutationResult result) => result switch
    {
        CartMutationResult.Success => Ok(),
        CartMutationResult.Invalid => BadRequest(new { message = "Số lượng không hợp lệ." }),
        CartMutationResult.NotAvailable => NotFound(new { message = "Quy cách này hiện không còn bán." }),
        CartMutationResult.NotFound => NotFound(new { message = "Không tìm thấy dòng giỏ hàng." }),
        _ => Conflict(new { message = "Giỏ hàng vừa được thay đổi. Hãy tải lại giỏ hàng rồi thử lại." })
    };

    public sealed record CartAddRequest(int ProductOptionId, int Quantity);
    public sealed record CartChangeRequest(int Id, int Quantity, string ConcurrencyToken);
}

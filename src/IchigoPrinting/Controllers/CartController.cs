using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public sealed class CartController(ProductCatalog catalog, IWebHostEnvironment environment) : Controller
{
    [HttpGet]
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
}

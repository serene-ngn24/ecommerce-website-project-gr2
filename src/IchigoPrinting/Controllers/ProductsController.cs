using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class ProductsController(ProductCatalog catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? category, CancellationToken cancellationToken)
    {
        return View(await catalog.GetListAsync(category, cancellationToken));
    }
}

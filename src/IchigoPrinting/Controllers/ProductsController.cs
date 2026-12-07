using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class ProductsController(ProductCatalog catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ProductFilters filters, CancellationToken cancellationToken)
    {
        return View(await catalog.GetListAsync(filters, ModelState.IsValid, cancellationToken));
    }
}

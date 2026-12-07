using IchigoPrinting.Services;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public class HomeController(ProductCatalog catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await catalog.GetFeaturedAsync(cancellationToken));
    }
}

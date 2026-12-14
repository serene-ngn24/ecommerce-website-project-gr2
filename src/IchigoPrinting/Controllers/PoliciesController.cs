using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

// Static policy pages linked from the header top bar and the footer.
[Route("chinh-sach")]
public class PoliciesController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => RedirectToAction(nameof(Ordering));

    [HttpGet("dat-hang")]
    public IActionResult Ordering() => View();

    [HttpGet("giao-hang")]
    public IActionResult Shipping() => View();

    [HttpGet("bao-mat")]
    public IActionResult Privacy() => View();
}

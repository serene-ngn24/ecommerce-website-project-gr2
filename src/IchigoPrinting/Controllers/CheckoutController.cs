using Microsoft.AspNetCore.Mvc;
namespace IchigoPrinting.Controllers;
public sealed class CheckoutController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Checkout", new { area = "Customer" });
}

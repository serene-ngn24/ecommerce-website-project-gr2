using IchigoPrinting.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

// GHN two-level address lists (province, then ward) for every address form: checkout, the customer order page and
// the staff order page. Lists are cached in memory for 12 hours and on disk as a fallback when GHN is down.
[Authorize, Route("dia-chi")]
public sealed class AddressController(GhnShipping carrier) : Controller
{
    [HttpGet("tinh-thanh")]
    public async Task<IActionResult> Provinces(CancellationToken ct)
    {
        var provinces = await carrier.ProvincesAsync(ct);
        return provinces is null ? StatusCode(503, new { error = GhnShipping.Describe("error") }) : Json(provinces);
    }

    [HttpGet("phuong-xa")]
    public async Task<IActionResult> Wards(int provinceId, CancellationToken ct)
    {
        var wards = await carrier.WardsAsync(provinceId, ct);
        return wards is null ? StatusCode(503, new { error = GhnShipping.Describe("error") }) : Json(wards);
    }
}

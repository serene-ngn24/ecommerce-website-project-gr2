using IchigoPrinting.Data;

namespace IchigoPrinting.Controllers;

public static class LegacyCatalogRoutes
{
    public static void MapLegacyCatalog(this WebApplication app)
    {
        app.MapGet("/ecommerce-project/index.html", () => Results.LocalRedirect("~/"));
        app.MapGet("/ecommerce-project/product.html", () => Results.LocalRedirect("~/Products"));
        app.MapGet("/ecommerce-project/cart.html", () => Results.LocalRedirect("~/Cart"));
        app.MapGet("/ecommerce-project/about.html", () => Results.LocalRedirect("~/About"));
        app.MapGet("/ecommerce-project/product-detail.html", (int? id) =>
            DemoData.GetPrototypeProductSlug(id ?? 1) is { } slug ? Results.RedirectToRoute("ProductDetails", new { slug }) : Results.NotFound());
    }
}

using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

internal static class BlogPreview
{
    internal static bool Allowed(HttpContext context, IWebHostEnvironment environment) =>
        environment.IsDevelopment()
        && context.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]"
        && context.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address);

    internal static void Enable(Controller controller)
    {
        controller.ViewData["BlogPreview"] = true;
        controller.ViewData["NoIndex"] = true;
        controller.Response.Headers.CacheControl = "no-store";
    }
}

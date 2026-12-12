using IchigoPrinting.Services;

namespace IchigoPrinting.Hubs;

public static class ChatHosting
{
    public static void AddLiveChat(this IServiceCollection services)
    {
        services.AddDataProtection();
        services.AddScoped<ChatAccess>();
        services.AddScoped<ChatService>();
        services.AddSignalR(options => options.MaximumReceiveMessageSize = 8192);
    }

    public static void MapLiveChat(this WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            if (ChatAccess.HasGuestSessionOnAccount(context))
            {
                var services = context.RequestServices;
                await services.GetRequiredService<ChatAccess>()
                    .EndGuestSessionForAccountAsync(context, services.GetRequiredService<ChatService>());
            }
            if (context.Request.Path.StartsWithSegments("/hubs/chat") &&
                context.Request.Headers.TryGetValue("Origin", out var origin) &&
                (!Uri.TryCreate(origin.ToString(), UriKind.Absolute, out var source) ||
                 !string.Equals(source.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase) ||
                 !string.Equals(source.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
            await next(context);
        });
        app.MapHub<ChatHub>("/hubs/chat", options => options.CloseOnAuthenticationExpiration = true);
    }

    public static void MapStaffChat(this WebApplication app) =>
        app.MapAreaControllerRoute("staff-chat", "Staff", "Staff/ChatInbox/{action=Index}/{id?}",
            defaults: new { controller = "ChatInbox" }, constraints: new { controller = "ChatInbox" });
}

using System.Security.Claims;
using IchigoPrinting.Services;

namespace IchigoPrinting.Infrastructure;

public static class OrderNotificationSetup
{
    public const string CustomerPolicy = "CustomerOrderNotifications";

    public static IServiceCollection AddOrderNotifications(this IServiceCollection services)
    {
        services.AddScoped<OrderNotifications>();
        return services.AddAuthorization(options => options.AddPolicy(CustomerPolicy, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole("Customer")
            .RequireAssertion(context =>
                !context.User.IsInRole("Staff") && !context.User.IsInRole("Admin") &&
                !string.IsNullOrWhiteSpace(context.User.FindFirstValue(ClaimTypes.NameIdentifier)))));
    }
}

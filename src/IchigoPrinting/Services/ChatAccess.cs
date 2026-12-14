using System.Security.Cryptography;
using System.Text;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace IchigoPrinting.Services;

public sealed class ChatAccess(IDataProtectionProvider protection, UserManager<ApplicationUser> users)
{
    private const string GuestCookie = "Ichigo.ChatGuest";
    private readonly ITimeLimitedDataProtector guestProtector =
        protection.CreateProtector("IchigoPrinting.ChatGuest.v1").ToTimeLimitedDataProtector();

    public async Task<ChatActor?> IdentifyAsync(HttpContext context, bool startGuest = false)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var user = await users.GetUserAsync(context.User);
            if (user?.IsActive != true)
            {
                return null;
            }
            // Staff answer customers; Admin can step in too (F22 to F28 are for NV and QTV).
            if ((context.User.IsInRole("Staff") && await users.IsInRoleAsync(user, "Staff")) ||
                (context.User.IsInRole("Admin") && await users.IsInRoleAsync(user, "Admin")))
            {
                return new(user.Id, null, true);
            }
            return context.User.IsInRole("Customer") && await users.IsInRoleAsync(user, "Customer")
                ? new(user.Id, null, false)
                : null;
        }

        if (context.Request.Cookies.TryGetValue(GuestCookie, out var cookie))
        {
            try { return new(null, Hash(guestProtector.Unprotect(cookie)), false); }
            catch (CryptographicException) { }
        }
        if (!startGuest)
        {
            return null;
        }

        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var lifetime = TimeSpan.FromDays(30);
        var options = CookieOptions(context);
        options.MaxAge = lifetime;
        context.Response.Cookies.Append(GuestCookie, guestProtector.Protect(secret, lifetime), options);
        return new(null, Hash(secret), false);
    }

    public static bool HasGuestSessionOnAccount(HttpContext context) =>
        context.User.Identity?.IsAuthenticated == true && context.Request.Cookies.ContainsKey(GuestCookie);

    /// <summary>
    /// After sign-in the guest cookie is retired. A customer keeps the chat they started as a guest in this browser.
    /// Staff and Admin accounts never take over a guest thread.
    /// </summary>
    public async Task EndGuestSessionForAccountAsync(HttpContext context, ChatService chat)
    {
        if (!HasGuestSessionOnAccount(context)) return;
        string? guestKey = null;
        try { guestKey = Hash(guestProtector.Unprotect(context.Request.Cookies[GuestCookie]!)); }
        catch (CryptographicException) { }

        var actor = guestKey is null ? null : await IdentifyAsync(context);
        if (actor is { IsStaff: false, UserId: { } customerId } &&
            !await chat.AdoptGuestConversationAsync(guestKey!, customerId, context.RequestAborted))
        {
            return;
        }
        context.Response.Cookies.Delete(GuestCookie, CookieOptions(context));
    }

    internal static string Hash(string input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Strict,
        Secure = context.Request.IsHttps || !context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(),
        Path = "/"
    };
}

public sealed record ChatActor(string? UserId, string? GuestKey, bool IsStaff)
{
    public string Session => ChatAccess.Hash(IsStaff ? "staff:" + UserId : "customer:" + (UserId ?? GuestKey));
    public string Group => IsStaff ? "staff-chat" : $"customer-chat:{Session}";
}

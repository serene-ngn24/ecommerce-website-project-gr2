using System.Text;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;

namespace IchigoPrinting.Controllers;

public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signInManager,
    Notifications notifications, IMemoryCache cache) : Controller
{
    private const string CustomerRole = "Customer";
    private static readonly string[] KnownRoles = ["Admin", "Staff", CustomerRole];

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new AccountLoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AccountLoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByEmailAsync(model.Email.Trim());
        // Admin, Staff and Customer accounts all sign in here; accounts without one of these roles are rejected.
        IList<string> roles = user is null ? [] : await users.GetRolesAsync(user);
        if (user is null || !user.IsActive || !roles.Any(role => KnownRoles.Contains(role)))
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng, hoặc tài khoản chưa được cấp quyền.");
            return View(model);
        }
        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
            return RedirectToHome(roles);
        }
        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Tài khoản tạm khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau."
            : "Email hoặc mật khẩu không đúng.");
        return View(model);
    }

    // Basic customer self-registration. Account and role management for Admin stays in GD5-05.
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new AccountRegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(AccountRegisterViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim();
        if (await users.FindByEmailAsync(email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được dùng để đăng ký.");
            return View(model);
        }

        var user = new ApplicationUser { UserName = email, Email = email, FullName = model.FullName.Trim() };
        var created = await users.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors) ModelState.AddModelError(string.Empty, Translate(error));
            return View(model);
        }

        // New public accounts only ever receive the Customer role.
        var assigned = await users.AddToRoleAsync(user, CustomerRole);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            ModelState.AddModelError(string.Empty, "Hệ thống chưa sẵn sàng cấp quyền khách hàng. Vui lòng thử lại sau.");
            return View(model);
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl)) return LocalRedirect(model.ReturnUrl);
        TempData["AccountNotice"] = "Đăng ký thành công. Chào mừng bạn đến với Ichigo Printing.";
        return RedirectToAction("Index", "Account", new { area = "Customer" });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    // Quên mật khẩu. The answer is the same whether or not the email has an account, so the page cannot be used
    // to find out who is registered. One email per address every two minutes.
    [HttpGet]
    public IActionResult ForgotPassword() => View(new AccountForgotPasswordViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(AccountForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var email = model.Email.Trim();
        var throttleKey = "pwd-reset:" + email.ToUpperInvariant();
        if (!cache.TryGetValue(throttleKey, out _))
        {
            cache.Set(throttleKey, true, TimeSpan.FromMinutes(2));
            var user = await users.FindByEmailAsync(email);
            if (user is { IsActive: true, Email: not null })
            {
                var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GeneratePasswordResetTokenAsync(user)));
                var link = notifications.BaseUrl(Request) + Url.Action(nameof(ResetPassword), new { userId = user.Id, token });
                notifications.PasswordReset(user, link);
            }
        }
        TempData["AuthNotice"] = "Nếu email này đã đăng ký, bạn sẽ nhận được liên kết đặt lại mật khẩu trong vài phút. Hãy kiểm tra cả thư mục Spam.";
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet]
    public IActionResult ResetPassword(string? userId, string? token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token)) return RedirectToAction(nameof(ForgotPassword));
        return View(new AccountResetPasswordViewModel { UserId = userId, Token = token });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(AccountResetPasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.FindByIdAsync(model.UserId);
        string token;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(model.Token)); }
        catch (FormatException) { token = ""; }
        var result = user is { IsActive: true } && token.Length > 0
            ? await users.ResetPasswordAsync(user, token, model.NewPassword)
            : IdentityResult.Failed(new IdentityError { Code = "InvalidToken" });
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Code == "InvalidToken"
                    ? "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn. Hãy yêu cầu liên kết mới."
                    : Translate(error));
            return View(model);
        }
        // A forgotten password often means a locked account; a successful reset unlocks it.
        await users.ResetAccessFailedCountAsync(user!);
        await users.SetLockoutEndDateAsync(user!, null);
        notifications.PasswordChanged(user!, notifications.BaseUrl(Request));
        TempData["AuthNotice"] = "Đã đặt mật khẩu mới. Bạn đăng nhập bằng mật khẩu mới nhé.";
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToHome(IList<string> roles)
    {
        if (roles.Contains("Admin")) return RedirectToAction("Index", "Products", new { area = "Admin" });
        if (roles.Contains("Staff")) return RedirectToAction("Index", "Orders", new { area = "Staff" });
        return RedirectToAction("Index", "Account", new { area = "Customer" });
    }

    internal static string Translate(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "Mật khẩu cần ít nhất một chữ số.",
        nameof(IdentityErrorDescriber.PasswordRequiresLower) => "Mật khẩu cần ít nhất một chữ thường.",
        nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "Mật khẩu cần ít nhất một chữ in hoa.",
        nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => "Mật khẩu cần ít nhất một ký tự đặc biệt.",
        nameof(IdentityErrorDescriber.PasswordTooShort) => "Mật khẩu quá ngắn.",
        nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.DuplicateEmail) =>
            "Email này đã được dùng để đăng ký.",
        nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) => "Email không hợp lệ.",
        _ => "Không thể tạo tài khoản. Vui lòng kiểm tra lại thông tin."
    };
}

using IchigoPrinting.Models;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Controllers;

public sealed class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signInManager) : Controller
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

    private IActionResult RedirectToHome(IList<string> roles)
    {
        if (roles.Contains("Admin")) return RedirectToAction("Index", "Products", new { area = "Admin" });
        if (roles.Contains("Staff")) return RedirectToAction("Index", "ChatInbox", new { area = "Staff" });
        return RedirectToAction("Index", "Account", new { area = "Customer" });
    }

    private static string Translate(IdentityError error) => error.Code switch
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

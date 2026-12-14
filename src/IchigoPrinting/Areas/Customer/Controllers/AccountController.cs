using System.Security.Claims;
using IchigoPrinting.Models;
using IchigoPrinting.Services;
using IchigoPrinting.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace IchigoPrinting.Areas.Customer.Controllers;

// GD5-15: "Tài khoản của tôi". Only the signed-in customer's own data is read or changed.
[Area("Customer"), Authorize(Roles = "Customer")]
public sealed class AccountController(CustomerAccount account, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signInManager, Notifications notifications) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        var name = string.IsNullOrWhiteSpace(user.FullName) ? user.Email ?? "bạn" : user.FullName;
        return View(await account.GetOverviewAsync(user.Id, name, ct));
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return View(new AccountProfileViewModel
        {
            FullName = user.FullName ?? "",
            PhoneNumber = user.PhoneNumber,
            Email = user.Email ?? ""
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(AccountProfileViewModel model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        // Email is the sign-in name: it is never taken from this form and changes only on the Email page with the current password.
        model.Email = user.Email ?? "";
        model.FullName = model.FullName?.Trim() ?? "";
        model.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        ModelState.Remove(nameof(model.Email));
        if (!ModelState.IsValid) return View(model);

        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Chưa lưu được thông tin. Vui lòng thử lại.");
            return View(model);
        }
        TempData["AccountNotice"] = "Đã lưu thông tin cá nhân.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Email()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        return View(new AccountEmailViewModel { CurrentEmail = user.Email ?? "" });
    }

    // The login email is also the user name, so both change together after the current password is confirmed.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Email(AccountEmailViewModel model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        model.CurrentEmail = user.Email ?? "";
        ModelState.Remove(nameof(model.CurrentEmail));
        if (!ModelState.IsValid) return View(model);

        var newEmail = model.NewEmail.Trim();
        if (string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.NewEmail), "Email mới trùng với email hiện tại.");
        else if (await users.FindByEmailAsync(newEmail) is not null || await users.FindByNameAsync(newEmail) is not null)
            ModelState.AddModelError(nameof(model.NewEmail), "Email này đã được dùng cho tài khoản khác.");
        if (!ModelState.IsValid) return View(model);

        var check = await signInManager.CheckPasswordSignInAsync(user, model.CurrentPassword, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), check.IsLockedOut
                ? "Tài khoản tạm khóa do nhập sai nhiều lần. Vui lòng thử lại sau."
                : "Mật khẩu hiện tại không đúng.");
            return View(model);
        }

        user.Email = newEmail;
        user.UserName = newEmail;
        user.EmailConfirmed = false;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Chưa đổi được email. Vui lòng thử lại.");
            return View(model);
        }
        await users.UpdateSecurityStampAsync(user);
        await signInManager.RefreshSignInAsync(user);
        TempData["AccountNotice"] = $"Đã đổi email đăng nhập thành {newEmail}. Lần sau hãy đăng nhập bằng email mới.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult Password() => View(new AccountChangePasswordViewModel());

    // Đổi mật khẩu: needs the current password; other signed-in browsers are signed out by the new security stamp.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Password(AccountChangePasswordViewModel model)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Challenge();
        if (!ModelState.IsValid) return View(model);
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code == "PasswordMismatch" ? nameof(model.CurrentPassword) : string.Empty,
                    error.Code == "PasswordMismatch" ? "Mật khẩu hiện tại không đúng." : IchigoPrinting.Controllers.AccountController.Translate(error));
            return View(model);
        }
        await signInManager.RefreshSignInAsync(user);
        notifications.PasswordChanged(user, notifications.BaseUrl(Request));
        TempData["AccountNotice"] = "Đã đổi mật khẩu.";
        return RedirectToAction(nameof(Profile));
    }
}

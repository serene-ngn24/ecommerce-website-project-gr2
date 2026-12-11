
using IchigoPrinting.Areas.Admin.ViewModels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin"), AutoValidateAntiforgeryToken]
public sealed class UsersController(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles) : Controller
{
    private static readonly string[] KnownRoles =
    [
        "Customer",
        "Staff",
        "Admin"
    ];

    // Hiển thị danh sách tài khoản và tìm kiếm người dùng.
    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        CancellationToken cancellationToken)
    {
        var query = users.Users.AsNoTracking();

        search = search?.Trim();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(user =>
                (user.FullName ?? "").Contains(search) ||
                (user.Email ?? "").Contains(search));
        }

        var accounts = await query
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);

        var items = new List<AdminUserListItem>();

        foreach (var user in accounts)
        {
            var userRoles = await users.GetRolesAsync(user);

            items.Add(new AdminUserListItem(
                user.Id,
                user.FullName,
                user.Email,
                user.IsActive,
                userRoles.FirstOrDefault() ?? "Chưa có quyền"
            ));
        }

        return View("~/Areas/Admin/Views/UserManagement/Index.cshtml",
            new AdminUserList(items, search));
    }

    // Cập nhật vai trò tài khoản.
    [HttpPost]
    public async Task<IActionResult> UpdateRole(
        UpdateUserRoleForm form,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid ||
            !KnownRoles.Contains(form.Role))
        {
            TempData["Error"] = "Thông tin vai trò không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var user = await users.FindByIdAsync(form.UserId);

        if (user is null)
        {
            return NotFound();
        }

        var newRole = form.Role;

        if (!await roles.RoleExistsAsync(newRole))
        {
            TempData["Error"] = "Vai trò không tồn tại trong hệ thống.";
            return RedirectToAction(nameof(Index));
        }

        var currentRoles = await users.GetRolesAsync(user);

        if (currentRoles.Count == 1 && currentRoles[0] == newRole)
        {
            TempData["Error"] = "Tài khoản đã có vai trò này.";
            return RedirectToAction(nameof(Index));
        }

        // Không cho Admin tự thay đổi quyền của chính mình.
        if (users.GetUserId(User) == user.Id)
        {
            TempData["Error"] = "Bạn không thể tự thay đổi vai trò của mình.";
            return RedirectToAction(nameof(Index));
        }

        // Không cho phép hạ quyền Admin cuối cùng.
        if (currentRoles.Contains("Admin") && newRole != "Admin")
        {
            var adminCount = await users.GetUsersInRoleAsync("Admin");

            if (adminCount.Count <= 1)
            {
                TempData["Error"] =
                    "Không thể thay đổi vai trò của Admin cuối cùng.";

                return RedirectToAction(nameof(Index));
            }
        }

        // Transaction bảo vệ quá trình thay đổi vai trò.
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        if (currentRoles.Count > 0)
        {
            var removed = await users.RemoveFromRolesAsync(user, currentRoles);

            if (!removed.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                TempData["Error"] = "Không thể xóa vai trò hiện tại.";
                return RedirectToAction(nameof(Index));
            }
        }

        var added = await users.AddToRoleAsync(user, newRole);

        if (!added.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            TempData["Error"] = "Không thể cập nhật vai trò tài khoản.";
            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync(cancellationToken);

        TempData["Success"] = "Cập nhật vai trò thành công.";

        return RedirectToAction(nameof(Index));
    }
}

using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed record AdminUserListItem(
    string Id,
    string? FullName,
    string? Email,
    bool IsActive,
    string Role
);

public sealed class UpdateUserRoleForm
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;
}

public sealed record AdminUserList(
    IReadOnlyList<AdminUserListItem> Users,
    string? Search
);
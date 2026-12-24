using MyERP.Application.Dtos.Security;
using MyERP.Application.ReadModels.Security;
using MyERP.Domain.Security;

namespace MyERP.Web.Modules.Admin.ViewModels;

public static class UserViewModelMappings
{
    public static UserListItemViewModel ToListItemViewModel(this AdminUser user, string? currentUserId) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        IsActive = user.IsActive,
        IsCurrentUser = user.Id == currentUserId,
        IsSuperAdmin = user.IsSuperAdmin,
        AccessExpiresAt = ToLocal(user.AccessExpiresAtUtc)
    };

    public static UserFormViewModel ToEditFormViewModel(this AdminUser user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        AccessExpiresAtLocal = ToLocal(user.AccessExpiresAtUtc),
        RoleOptions = BuildRoleOptions(user.Role)
    };

    public static CreateUserRequestDto ToCreateRequest(this UserFormViewModel form) => new()
    {
        FullName = form.FullName,
        Email = form.Email,
        Role = form.Role,
        Password = form.Password ?? string.Empty,
        AccessExpiresAtUtc = ToUtc(form.AccessExpiresAtLocal)
    };

    public static UpdateUserRequestDto ToUpdateRequest(this UserFormViewModel form) => new()
    {
        FullName = form.FullName,
        Role = form.Role,
        NewPassword = string.IsNullOrWhiteSpace(form.NewPassword) ? null : form.NewPassword,
        AccessExpiresAtUtc = ToUtc(form.AccessExpiresAtLocal)
    };

    public static void PopulateRoles(this UserFormViewModel form)
    {
        // A placeholder, so a new user is never silently created with
        // whichever role happens to sort first (Administrator).
        form.RoleOptions = BuildRoleOptions(form.Role);
    }

    private static DateTime? ToUtc(DateTime? local)
        => local.HasValue
            ? DateTime.SpecifyKind(local.Value, DateTimeKind.Local).ToUniversalTime()
            : null;

    private static DateTime? ToLocal(DateTime? utc)
        => utc.HasValue
            ? DateTime.SpecifyKind(utc.Value, DateTimeKind.Utc).ToLocalTime()
            : null;

    private static List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> BuildRoleOptions(string? selectedRole)
    {
        var options = new List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem>
        {
            new("-- Select a role --", "", string.IsNullOrEmpty(selectedRole))
        };
        options.AddRange(AppRoles.All.Select(role =>
            new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(role, role, role == selectedRole)));
        return options;
    }
}

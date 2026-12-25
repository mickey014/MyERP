using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyERP.Web.Modules.Admin.ViewModels;

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsCurrentUser { get; set; }
    public bool IsSuperAdmin { get; set; }
    public DateTime? AccessExpiresAt { get; set; }
}

public class UserFormViewModel
{
    public string? Id { get; set; }

    /// <summary>Idempotency key for the create form; held across a failed post.</summary>
    public Guid IdempotencyKey { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a role.")]
    public string Role { get; set; } = string.Empty;

    /// <summary>Create only — required there, enforced in the controller.</summary>
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    /// <summary>Edit only — leave blank to keep the current password.</summary>
    [DataType(DataType.Password)]
    [Display(Name = "New password")]
    public string? NewPassword { get; set; }

    /// <summary>Optional fixed access expiry, entered in the server's local time.</summary>
    [Display(Name = "Access expires at")]
    public DateTime? AccessExpiresAtLocal { get; set; }

    public List<SelectListItem> RoleOptions { get; set; } = new();
}

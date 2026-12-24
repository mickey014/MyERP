using System.ComponentModel.DataAnnotations;

namespace MyERP.Application.Dtos.Security;

public sealed class CreateUserRequestDto
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a role.")]
    public string Role { get; set; } = string.Empty;

    [Required(ErrorMessage = "Set a starting password.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public DateTime? AccessExpiresAtUtc { get; set; }
}

public sealed class UpdateUserRequestDto
{
    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a role.")]
    public string Role { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? NewPassword { get; set; }

    public DateTime? AccessExpiresAtUtc { get; set; }
}

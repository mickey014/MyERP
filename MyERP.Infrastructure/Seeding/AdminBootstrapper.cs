using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Application.Common;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// One-time Production administrator bootstrap. Creates the five Identity
/// roles and the first Administrator only when no users exist. This is not an
/// <see cref="ISeeder"/>: it never runs through <c>--seed</c>, never creates
/// demo data and never writes <c>SeederFlags</c>.
/// </summary>
public sealed class AdminBootstrapper(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    ILogger<AdminBootstrapper> logger)
{
    public async Task<Result> BootstrapAsync(
        string? email,
        string? password,
        CancellationToken cancellationToken = default)
    {
        if (await userManager.Users.AnyAsync(cancellationToken))
        {
            return Result.Conflict(
                "Bootstrap refused: the database already has at least one user.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return Result.Failure(
                "A bootstrap password is required. Set Bootstrap:AdminPassword " +
                "(use the Bootstrap__AdminPassword environment variable).");
        }

        email = string.IsNullOrWhiteSpace(email)
            ? SystemAccounts.SuperAdminEmail
            : email.Trim();

        foreach (var role in AppRoles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
            if (!roleResult.Succeeded)
            {
                return Result.Failure(
                    $"Could not create role '{role}': {Describe(roleResult)}");
            }
        }

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "System Administrator"
        };

        var created = await userManager.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            return Result.Failure(
                $"Could not create the bootstrap administrator: {Describe(created)}");
        }

        var roleAssigned = await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
        if (!roleAssigned.Succeeded)
        {
            // Do not leave a user with no role behind: a second run would
            // refuse and the operator would be locked out of the admin UI.
            var deleted = await userManager.DeleteAsync(admin);
            var error =
                $"Could not assign the Administrator role: {Describe(roleAssigned)}";
            if (!deleted.Succeeded)
            {
                error += $" The partially created user could not be removed: {Describe(deleted)}";
            }

            return Result.Failure(error);
        }

        logger.LogInformation(
            "Created the Production bootstrap administrator {Email}. Super admin: {IsSuperAdmin}.",
            email,
            SystemAccounts.IsSuperAdmin(email));

        return Result.Success();
    }

    private static string Describe(IdentityResult result)
        => string.Join("; ", result.Errors.Select(error => error.Description));
}

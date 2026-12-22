using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Makes a fresh database usable: creates the five roles and, only when there
/// are no users at all, the first Administrator. Runs only through the explicit
/// <c>--seed</c> path; normal app startup never creates accounts.
/// </summary>
public sealed class IdentitySeeder(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<IdentitySeeder> logger) : ISeeder
{
    private const string DevelopmentFallbackPassword = "Admin#12345";

    public string Feature => SeederFeatures.Identity;

    public int Order => 5;

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        if (userManager.Users.Any())
        {
            return;
        }

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrWhiteSpace(email))
        {
            email = SystemAccounts.SuperAdminEmail;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            if (!environment.IsDevelopment())
            {
                logger.LogWarning(
                    "No users exist and Seed:AdminPassword is not set, so no administrator was created. " +
                    "Set Seed:AdminEmail and Seed:AdminPassword (user-secrets or environment variables) and run --seed again.");
                return;
            }

            password = DevelopmentFallbackPassword;
            logger.LogWarning(
                "Created the first administrator with the DEVELOPMENT default password. Change it after signing in.");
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
            logger.LogError(
                "Could not create the first administrator: {Errors}",
                string.Join("; ", created.Errors.Select(error => error.Description)));
            return;
        }

        await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
        logger.LogInformation("Created the first administrator: {Email}", email);
        if (SystemAccounts.IsSuperAdmin(email))
        {
            logger.LogInformation("{Email} is the protected super admin account.", email);
        }
    }
}

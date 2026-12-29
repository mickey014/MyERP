using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Application.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Seeding;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>
/// The one-time Production administrator bootstrap creates Identity data only
/// on an empty database and refuses to touch an initialized one.
/// </summary>
public class ProductionBootstrapTests : IntegrationTestBase
{
    private const string StrongPassword = "Bootstrap#2026";

    public ProductionBootstrapTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Bootstrap_Creates_All_Roles_And_Super_Admin_When_No_Users_Exist()
    {
        await ClearIdentityAsync();
        var flagsBefore = await Db.SeederFlags.CountAsync();
        var bootstrapper = Services.GetRequiredService<AdminBootstrapper>();

        var result = await bootstrapper.BootstrapAsync(null, StrongPassword);

        Assert.True(result.Succeeded, result.Error);

        Db.ChangeTracker.Clear();

        var roles = await Db.Roles.Select(role => role.Name!).ToListAsync();
        Assert.Equal(
            AppRoles.All.OrderBy(role => role, StringComparer.Ordinal),
            roles.OrderBy(role => role, StringComparer.Ordinal));

        var admin = Assert.Single(await Db.Users.ToListAsync());
        Assert.Equal(SystemAccounts.SuperAdminEmail, admin.Email);
        Assert.Equal(SystemAccounts.SuperAdminEmail, admin.UserName);
        Assert.Equal("System Administrator", admin.FullName);
        Assert.True(admin.EmailConfirmed);
        Assert.Null(admin.AccessExpiresAtUtc);
        Assert.True(SystemAccounts.IsSuperAdmin(admin.Email));

        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal([AppRoles.Administrator], await userManager.GetRolesAsync(admin));
        Assert.True(await userManager.CheckPasswordAsync(admin, StrongPassword));
        Assert.Equal(flagsBefore, await Db.SeederFlags.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_Refuses_When_A_User_Already_Exists()
    {
        var bootstrapper = Services.GetRequiredService<AdminBootstrapper>();

        var result = await bootstrapper.BootstrapAsync(
            "another-admin@businesserp.local",
            StrongPassword);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        Assert.Contains("already has at least one user", result.Error);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Users.CountAsync());
        Assert.False(await Db.Users.AnyAsync(user => user.Email == "another-admin@businesserp.local"));
        Assert.Equal(AppRoles.All.Length, await Db.Roles.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_Requires_A_Password_And_Creates_Nothing()
    {
        await ClearIdentityAsync();
        var bootstrapper = Services.GetRequiredService<AdminBootstrapper>();

        var result = await bootstrapper.BootstrapAsync(null, "  ");

        Assert.False(result.Succeeded);
        Assert.Contains("bootstrap password is required", result.Error);

        Db.ChangeTracker.Clear();
        Assert.Equal(0, await Db.Users.CountAsync());
        Assert.Equal(0, await Db.Roles.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_With_Invalid_Password_Leaves_No_User_And_Can_Be_Retried()
    {
        await ClearIdentityAsync();
        var bootstrapper = Services.GetRequiredService<AdminBootstrapper>();

        var failed = await bootstrapper.BootstrapAsync(null, "short");

        Assert.False(failed.Succeeded);
        Assert.Contains("Could not create the bootstrap administrator", failed.Error);

        Db.ChangeTracker.Clear();
        Assert.Equal(0, await Db.Users.CountAsync());
        Assert.Equal(AppRoles.All.Length, await Db.Roles.CountAsync());

        var retried = await bootstrapper.BootstrapAsync(null, StrongPassword);
        Assert.True(retried.Succeeded, retried.Error);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Users.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_With_A_Custom_Email_Creates_A_Regular_Administrator()
    {
        await ClearIdentityAsync();
        var bootstrapper = Services.GetRequiredService<AdminBootstrapper>();
        const string email = "operations-admin@example.com";

        var result = await bootstrapper.BootstrapAsync(email, StrongPassword);

        Assert.True(result.Succeeded, result.Error);

        Db.ChangeTracker.Clear();
        var admin = Assert.Single(await Db.Users.ToListAsync());
        Assert.Equal(email, admin.Email);
        Assert.False(SystemAccounts.IsSuperAdmin(admin.Email));

        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal([AppRoles.Administrator], await userManager.GetRolesAsync(admin));
    }

    private async Task ClearIdentityAsync()
    {
        Db.UserRoles.RemoveRange(Db.UserRoles);
        Db.RoleClaims.RemoveRange(Db.RoleClaims);
        Db.UserClaims.RemoveRange(Db.UserClaims);
        Db.UserLogins.RemoveRange(Db.UserLogins);
        Db.UserTokens.RemoveRange(Db.UserTokens);
        Db.Users.RemoveRange(Db.Users);
        Db.Roles.RemoveRange(Db.Roles);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }
}

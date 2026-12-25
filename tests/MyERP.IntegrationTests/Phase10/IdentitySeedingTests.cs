using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Seeding;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Phase 10: Identity seeding creates the five roles and one first administrator.</summary>
public class IdentitySeedingTests : IntegrationTestBase
{
    public IdentitySeedingTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Seed_Creates_All_Roles_And_The_First_Administrator()
    {
        Db.ChangeTracker.Clear();

        var roles = await Db.Roles.Select(role => role.Name!).ToListAsync();
        Assert.Equal(
            AppRoles.All.OrderBy(role => role, StringComparer.Ordinal),
            roles.OrderBy(role => role, StringComparer.Ordinal));

        var users = await Db.Users.ToListAsync();
        var admin = Assert.Single(users);
        Assert.Equal(MyERPWebFactory.AdminEmail, admin.Email);
        Assert.Equal("System Administrator", admin.FullName);

        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal([AppRoles.Administrator], await userManager.GetRolesAsync(admin));
    }

    [Fact]
    public async Task Seeding_Twice_Does_Not_Duplicate_Roles_Or_Users()
    {
        var seeder = Services.GetRequiredService<DatabaseSeeder>();

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        Db.ChangeTracker.Clear();
        Assert.Equal(5, await Db.Roles.CountAsync());
        Assert.Equal(1, await Db.Users.CountAsync());
        Assert.Equal(1, await Db.UserRoles.CountAsync());
    }
}

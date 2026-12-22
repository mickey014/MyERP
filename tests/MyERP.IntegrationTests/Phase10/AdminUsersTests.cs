using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Phase 10: Admin Users list, create, edit, password reset, and activation.</summary>
public class AdminUsersTests : Phase10TestBase
{
    private static readonly Regex IdempotencyKeyRegex = new(
        "name=\"IdempotencyKey\" value=\"(?<key>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public AdminUsersTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Users_Page_Lists_The_Seeded_Administrator_And_Marks_The_Current_User()
    {
        var (status, html) = await GetHtmlAsync("/Admin/Users");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("System Administrator", html);
        Assert.Contains(MyERPWebFactory.AdminEmail, html);
        Assert.Contains("Administrator", html);
        Assert.Contains("Super Admin", html);
        Assert.Contains("(you)", html);
        Assert.Contains("Add User", html);
    }

    [Fact]
    public async Task Add_User_Form_Shows_The_Idempotency_Guard_And_All_Roles()
    {
        var (status, html) = await GetHtmlAsync("/Admin/Users/Create");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("data-submit-once", html);
        Assert.True(Guid.TryParse(ExtractIdempotencyKey(html), out _));
        Assert.All(AppRoles.All, role => Assert.Contains($"value=\"{role}\"", html));
    }

    [Fact]
    public async Task Creating_A_User_Persists_It_And_The_User_Can_Sign_In()
    {
        var email = $"created-{Guid.NewGuid():N}@example.com";

        var response = await CreateUserThroughUiAsync(
            "New Cashier", email, AppRoles.Cashier, UserPassword);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        var user = await FindUserAsync(email);
        Assert.NotNull(user);
        Assert.Equal("New Cashier", user!.FullName);

        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Contains(AppRoles.Cashier, await userManager.GetRolesAsync(user));

        using var newClient = CreateClient();
        await SignInAsync(newClient, email, UserPassword);

        var (status, html) = await GetHtmlAsync(newClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("New Cashier", html);
    }

    [Fact]
    public async Task Failed_Create_Keeps_The_Same_Idempotency_Key_For_A_Retry()
    {
        var email = $"retry-{Guid.NewGuid():N}@example.com";
        var (_, formHtml) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(formHtml);
        var key = ExtractIdempotencyKey(formHtml);

        var failed = await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", key),
            ("FullName", "Retry User"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("Password", string.Empty));

        Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
        var failedHtml = await failed.Content.ReadAsStringAsync();
        Assert.Contains("Set a starting password.", failedHtml);
        Assert.Equal(key, ExtractIdempotencyKey(failedHtml));
        Assert.Null(await FindUserAsync(email));

        var retry = await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", key),
            ("FullName", "Retry User"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("Password", UserPassword));

        Assert.Equal(HttpStatusCode.Redirect, retry.StatusCode);
        Assert.NotNull(await FindUserAsync(email));
    }

    [Fact]
    public async Task Replaying_The_Same_Create_Request_Adds_Only_One_User()
    {
        var email = $"replay-{Guid.NewGuid():N}@example.com";
        var (_, formHtml) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(formHtml);
        var key = ExtractIdempotencyKey(formHtml);

        var fields = new (string, string?)[]
        {
            ("IdempotencyKey", key),
            ("FullName", "Replay User"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("Password", UserPassword)
        };

        var first = await PostFormAsync("/Admin/Users/Create", token, fields);
        var second = await PostFormAsync("/Admin/Users/Create", token, fields);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Users.CountAsync(user => user.Email == email));
    }

    [Fact]
    public async Task Creating_A_User_With_An_Invalid_Role_Is_Rejected()
    {
        var email = $"badrole-{Guid.NewGuid():N}@example.com";
        var (_, html) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(html);

        var response = await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", ExtractIdempotencyKey(html)),
            ("FullName", "Bad Role"),
            ("Email", email),
            ("Role", "Superuser"),
            ("Password", UserPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Choose a valid role.",
            await response.Content.ReadAsStringAsync());
        Assert.Null(await FindUserAsync(email));
    }

    [Fact]
    public async Task Creating_A_User_With_A_Duplicate_Email_Is_Rejected()
    {
        var (_, html) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(html);

        var response = await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", ExtractIdempotencyKey(html)),
            ("FullName", "Duplicate Admin"),
            ("Email", MyERPWebFactory.AdminEmail),
            ("Role", AppRoles.Cashier),
            ("Password", UserPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "already",
            await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);

        Db.ChangeTracker.Clear();
        Assert.Equal(1, await Db.Users.CountAsync(user => user.Email == MyERPWebFactory.AdminEmail));
    }

    [Fact]
    public async Task Editing_A_User_Updates_Name_And_Role_And_Keeps_Password_When_Blank()
    {
        var email = $"edit-{Guid.NewGuid():N}@example.com";
        await CreateUserThroughUiAsync("Edit Me", email, AppRoles.Cashier, UserPassword);
        var user = (await FindUserAsync(email))!;
        var oldStamp = user.SecurityStamp;

        var token = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{user.Id}");
        var response = await PostFormAsync(
            $"/Admin/Users/Edit/{user.Id}",
            token,
            ("FullName", "Edited Name"),
            ("Email", email),
            ("Role", AppRoles.Sales),
            ("NewPassword", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        var updated = (await FindUserAsync(email))!;
        Assert.Equal("Edited Name", updated.FullName);
        Assert.NotEqual(oldStamp, updated.SecurityStamp);

        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = await userManager.GetRolesAsync(updated);
        Assert.Equal([AppRoles.Sales], roles);

        using var signInClient = CreateClient();
        await SignInAsync(signInClient, email, UserPassword);
        var (status, _) = await GetHtmlAsync(signInClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task Editing_A_User_With_A_New_Password_Changes_It()
    {
        var email = $"reset-{Guid.NewGuid():N}@example.com";
        await CreateUserThroughUiAsync("Reset Me", email, AppRoles.Cashier, UserPassword);
        var user = (await FindUserAsync(email))!;

        var token = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{user.Id}");
        var response = await PostFormAsync(
            $"/Admin/Users/Edit/{user.Id}",
            token,
            ("FullName", "Reset Me"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("NewPassword", "NewPassw0rd!"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        using var oldClient = CreateClient();
        var oldLogin = await PostLoginAsync(oldClient, email, UserPassword);
        Assert.Equal(HttpStatusCode.OK, oldLogin.StatusCode);
        Assert.Contains("Invalid email or password.", await oldLogin.Content.ReadAsStringAsync());

        using var newClient = CreateClient();
        await SignInAsync(newClient, email, "NewPassw0rd!");
        var (status, _) = await GetHtmlAsync(newClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task Deactivating_And_Reactivating_A_User_Controls_Sign_In()
    {
        var email = $"toggle-{Guid.NewGuid():N}@example.com";
        await CreateUserThroughUiAsync("Toggle Me", email, AppRoles.Cashier, UserPassword);
        var user = (await FindUserAsync(email))!;

        var token = await GetAntiforgeryTokenAsync("/Admin/Users");
        var deactivated = await PostFormAsync($"/Admin/Users/Deactivate/{user.Id}", token);

        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(deactivated));

        var locked = (await FindUserAsync(email))!;
        Assert.NotNull(locked.LockoutEnd);
        Assert.True(locked.LockoutEnd > DateTimeOffset.UtcNow);

        using var blockedClient = CreateClient();
        var blocked = await PostLoginAsync(blockedClient, email, UserPassword);
        Assert.Equal(HttpStatusCode.OK, blocked.StatusCode);
        Assert.Contains(
            "This account is locked or deactivated.",
            await blocked.Content.ReadAsStringAsync());

        var (_, listAfterDeactivate) = await GetHtmlAsync("/Admin/Users");
        Assert.Contains("Deactivated", listAfterDeactivate);

        var activateToken = ExtractAntiforgeryToken(listAfterDeactivate);
        var activated = await PostFormAsync($"/Admin/Users/Activate/{user.Id}", activateToken);

        Assert.Equal(HttpStatusCode.Redirect, activated.StatusCode);

        var reactivated = (await FindUserAsync(email))!;
        Assert.True(reactivated.LockoutEnd is null || reactivated.LockoutEnd <= DateTimeOffset.UtcNow);
        Assert.Equal(0, reactivated.AccessFailedCount);

        using var allowedClient = CreateClient();
        await SignInAsync(allowedClient, email, UserPassword);
        var (status, _) = await GetHtmlAsync(allowedClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task Administrator_Cannot_Deactivate_Themselves()
    {
        Db.ChangeTracker.Clear();
        var admin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);
        var token = await GetAntiforgeryTokenAsync("/Admin/Users");

        var response = await PostFormAsync($"/Admin/Users/Deactivate/{admin.Id}", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        var (status, html) = await GetHtmlAsync("/Admin/Users");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("deactivate your own account.", html);
        Assert.DoesNotContain($"/Admin/Users/Deactivate/{admin.Id}", html);

        Db.ChangeTracker.Clear();
        var stillActive = await Db.Users.SingleAsync(user => user.Id == admin.Id);
        Assert.True(stillActive.LockoutEnd is null || stillActive.LockoutEnd <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Super_Admin_Cannot_Be_Deactivated_Or_Reactivated_By_Another_Administrator()
    {
        var email = $"other-admin-{Guid.NewGuid():N}@example.com";
        await CreateUserThroughUiAsync("Other Admin", email, AppRoles.Administrator, UserPassword);

        Db.ChangeTracker.Clear();
        var superAdmin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);

        using var otherAdmin = CreateClient();
        await SignInAsync(otherAdmin, email, UserPassword);

        var (status, html) = await GetHtmlAsync(otherAdmin, "/Admin/Users");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Super Admin", html);
        Assert.DoesNotContain($"/Admin/Users/Deactivate/{superAdmin.Id}", html);
        Assert.DoesNotContain($"/Admin/Users/Activate/{superAdmin.Id}", html);

        var token = ExtractAntiforgeryToken(html);
        var deactivate = await PostFormAsync(
            otherAdmin, $"/Admin/Users/Deactivate/{superAdmin.Id}", token);
        Assert.Equal(HttpStatusCode.Redirect, deactivate.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(deactivate));

        var (_, afterDeactivate) = await GetHtmlAsync(otherAdmin, "/Admin/Users");
        Assert.Contains("The super admin account", afterDeactivate);

        Db.ChangeTracker.Clear();
        var stillActive = await Db.Users.SingleAsync(user => user.Id == superAdmin.Id);
        Assert.True(stillActive.LockoutEnd is null || stillActive.LockoutEnd <= DateTimeOffset.UtcNow);

        var activateToken = ExtractAntiforgeryToken(afterDeactivate);
        var activate = await PostFormAsync(
            otherAdmin, $"/Admin/Users/Activate/{superAdmin.Id}", activateToken);
        Assert.Equal(HttpStatusCode.Redirect, activate.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(activate));

        var (_, afterActivate) = await GetHtmlAsync(otherAdmin, "/Admin/Users");
        Assert.Contains("The super admin account", afterActivate);

        Db.ChangeTracker.Clear();
        var unchanged = await Db.Users.SingleAsync(user => user.Id == superAdmin.Id);
        Assert.True(unchanged.LockoutEnd is null || unchanged.LockoutEnd <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Super_Admin_Can_Only_Be_Edited_By_Itself()
    {
        var email = $"edit-admin-{Guid.NewGuid():N}@example.com";
        await CreateUserThroughUiAsync("Edit Admin", email, AppRoles.Administrator, UserPassword);

        Db.ChangeTracker.Clear();
        var superAdmin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);
        var originalName = superAdmin.FullName;

        using var otherAdmin = CreateClient();
        await SignInAsync(otherAdmin, email, UserPassword);

        var (status, html) = await GetHtmlAsync(otherAdmin, "/Admin/Users");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.DoesNotContain($"/Admin/Users/Edit/{superAdmin.Id}", html);

        var token = ExtractAntiforgeryToken(html);
        var response = await PostFormAsync(
            otherAdmin,
            $"/Admin/Users/Edit/{superAdmin.Id}",
            token,
            ("FullName", "Hijacked Name"),
            ("Email", superAdmin.Email!),
            ("Role", AppRoles.Administrator),
            ("NewPassword", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        var (_, afterRejected) = await GetHtmlAsync(otherAdmin, "/Admin/Users");
        Assert.Contains("The super admin account can only be edited by itself.", afterRejected);

        Db.ChangeTracker.Clear();
        var unchanged = await Db.Users.SingleAsync(user => user.Id == superAdmin.Id);
        Assert.Equal(originalName, unchanged.FullName);

        // The super admin can still edit itself.
        var (_, selfHtml) = await GetHtmlAsync("/Admin/Users");
        Assert.Contains($"/Admin/Users/Edit/{superAdmin.Id}", selfHtml);

        var selfToken = ExtractAntiforgeryToken(selfHtml);
        var selfResponse = await PostFormAsync(
            $"/Admin/Users/Edit/{superAdmin.Id}",
            selfToken,
            ("FullName", originalName),
            ("Email", superAdmin.Email!),
            ("Role", AppRoles.Administrator),
            ("NewPassword", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, selfResponse.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(selfResponse));

        Db.ChangeTracker.Clear();
        var stillThere = await Db.Users.SingleAsync(user => user.Id == superAdmin.Id);
        Assert.Equal(originalName, stillThere.FullName);
    }

    [Fact]
    public async Task The_Only_Active_Administrator_Cannot_Be_Moved_Off_The_Role()
    {
        Db.ChangeTracker.Clear();
        var admin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);
        var token = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{admin.Id}");

        var response = await PostFormAsync(
            $"/Admin/Users/Edit/{admin.Id}",
            token,
            ("FullName", admin.FullName),
            ("Email", admin.Email),
            ("Role", AppRoles.Manager),
            ("NewPassword", string.Empty));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "This is the only active administrator",
            await response.Content.ReadAsStringAsync());

        Db.ChangeTracker.Clear();
        var unchanged = await Db.Users.SingleAsync(user => user.Id == admin.Id);
        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal([AppRoles.Administrator], await userManager.GetRolesAsync(unchanged));
    }

    [Fact]
    public async Task Administrator_Role_Can_Be_Changed_When_Another_Active_Administrator_Exists()
    {
        await CreateUserThroughUiAsync(
            "Second Admin",
            $"second-admin-{Guid.NewGuid():N}@example.com",
            AppRoles.Administrator,
            UserPassword);

        Db.ChangeTracker.Clear();
        var admin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);
        var token = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{admin.Id}");

        var response = await PostFormAsync(
            $"/Admin/Users/Edit/{admin.Id}",
            token,
            ("FullName", admin.FullName),
            ("Email", admin.Email),
            ("Role", AppRoles.Manager),
            ("NewPassword", string.Empty));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        Db.ChangeTracker.Clear();
        var changed = await Db.Users.SingleAsync(user => user.Id == admin.Id);
        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Equal([AppRoles.Manager], await userManager.GetRolesAsync(changed));
    }

    [Fact]
    public async Task Editing_A_Missing_User_Returns_Not_Found()
    {
        var response = await Client.GetAsync("/Admin/Users/Edit/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Deactivating_A_Missing_User_Reports_An_Error()
    {
        var token = await GetAntiforgeryTokenAsync("/Admin/Users");

        var response = await PostFormAsync("/Admin/Users/Deactivate/does-not-exist", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var (_, html) = await GetHtmlAsync("/Admin/Users");
        Assert.Contains("That user no longer exists.", html);
    }

    private async Task<HttpResponseMessage> CreateUserThroughUiAsync(
        string fullName,
        string email,
        string role,
        string password)
    {
        var (_, formHtml) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(formHtml);

        return await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", ExtractIdempotencyKey(formHtml)),
            ("FullName", fullName),
            ("Email", email),
            ("Role", role),
            ("Password", password));
    }

    private static string ExtractIdempotencyKey(string html)
    {
        var match = IdempotencyKeyRegex.Match(html);
        Assert.True(match.Success, "No idempotency key was rendered on the Add User form.");
        return match.Groups["key"].Value;
    }
}

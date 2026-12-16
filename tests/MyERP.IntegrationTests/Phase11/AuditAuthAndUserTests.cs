using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;
using MyERP.IntegrationTests.Phase10;

namespace MyERP.IntegrationTests.Phase11;

/// <summary>
/// Phase 11: explicit auth and user-management audit events. Passwords,
/// password hashes, and security stamps must never be recorded.
/// </summary>
public class AuditAuthAndUserTests : Phase10TestBase
{
    private static readonly Regex IdempotencyKeyRegex = new(
        "name=\"IdempotencyKey\" value=\"(?<key>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public AuditAuthAndUserTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task ClearAuditLogAsync()
    {
        Db.ChangeTracker.Clear();
        Db.AuditLogs.RemoveRange(await Db.AuditLogs.ToListAsync());
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private async Task<List<AuditLog>> AuditLogsAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.AuditLogs.AsNoTracking().OrderBy(entry => entry.AuditLogID).ToListAsync();
    }

    [Fact]
    public async Task Failed_SignIn_Is_Audited_Without_The_Password()
    {
        await ClearAuditLogAsync();

        var response = await PostLoginAsync(AnonymousClient, "nobody@example.com", "WrongPassw0rd!");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var failed = Assert.Single(await AuditLogsAsync(), entry => entry.Action == "Sign-in failed");
        Assert.Null(failed.UserID);
        Assert.Equal("nobody@example.com", failed.UserName);
        Assert.Contains("nobody@example.com", failed.NewValues);
        Assert.Contains("Invalid email or password", failed.NewValues);
        Assert.DoesNotContain("WrongPassw0rd!", failed.NewValues);
        Assert.Null(failed.OldValues);
    }

    [Fact]
    public async Task Successful_SignIn_SignOut_And_Inactivity_SignOut_Are_Audited()
    {
        await ClearAuditLogAsync();
        var email = $"audit-signin-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Audit Sign In", email, UserPassword, AppRoles.Cashier);

        using var client = CreateClient();
        await SignInAsync(client, email, UserPassword);

        var signedIn = Assert.Single(
            await AuditLogsAsync(),
            entry => entry.Action == "Signed in" && entry.EntityID == user.Id);
        Assert.Equal(user.Id, signedIn.UserID);
        Assert.Equal(email, signedIn.UserName);
        Assert.Contains(email, signedIn.NewValues);
        Assert.DoesNotContain(UserPassword, signedIn.NewValues ?? string.Empty);

        await SignOutAsync(client);

        var signedOut = Assert.Single(
            await AuditLogsAsync(),
            entry => entry.Action == "Signed out" && entry.EntityID == user.Id);
        Assert.Equal(user.Id, signedOut.UserID);
        Assert.Equal(email, signedOut.UserName);

        await SignInAsync(client, email, UserPassword);
        var timedOut = await client.GetAsync("/Account/TimedOut");
        Assert.Equal(HttpStatusCode.Redirect, timedOut.StatusCode);

        var inactivity = Assert.Single(
            await AuditLogsAsync(),
            entry => entry.Action == "Signed out (inactivity)" && entry.EntityID == user.Id);
        Assert.Equal(user.Id, inactivity.UserID);
        Assert.Equal(email, inactivity.UserName);
    }

    [Fact]
    public async Task Changing_Own_Password_Is_Audited_Without_Passwords()
    {
        await ClearAuditLogAsync();
        var email = $"audit-password-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Audit Password", email, UserPassword, AppRoles.Cashier);

        using var client = CreateClient();
        await SignInAsync(client, email, UserPassword);

        var token = await GetAntiforgeryTokenAsync(client, "/Account/ChangePassword");
        var response = await PostFormAsync(
            client,
            "/Account/ChangePassword",
            token,
            ("CurrentPassword", UserPassword),
            ("NewPassword", "NewPassw0rd!"),
            ("ConfirmPassword", "NewPassw0rd!"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var changed = Assert.Single(
            await AuditLogsAsync(),
            entry => entry.Action == "Changed own password" && entry.EntityID == user.Id);
        Assert.Equal(user.Id, changed.UserID);
        Assert.Equal(email, changed.UserName);
        Assert.Null(changed.OldValues);
        Assert.Null(changed.NewValues);
    }

    [Fact]
    public async Task User_Management_Actions_Are_Audited_Without_Secrets()
    {
        await ClearAuditLogAsync();
        var email = $"audit-admin-{Guid.NewGuid():N}@example.com";
        const string startingPassword = "StartPassw0rd!";
        const string resetPassword = "ResetPassw0rd!";

        var (_, createHtml) = await GetHtmlAsync("/Admin/Users/Create");
        var createToken = ExtractAntiforgeryToken(createHtml);
        var createKey = IdempotencyKeyRegex.Match(createHtml).Groups["key"].Value;

        var createdResponse = await PostFormAsync(
            "/Admin/Users/Create",
            createToken,
            ("IdempotencyKey", createKey),
            ("FullName", "Audit Managed"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("Password", startingPassword));
        Assert.Equal(HttpStatusCode.Redirect, createdResponse.StatusCode);

        var createdUser = (await FindUserAsync(email))!;
        var initialHash = createdUser.PasswordHash;
        var initialStamp = createdUser.SecurityStamp;

        var editToken = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{createdUser.Id}");
        var editedResponse = await PostFormAsync(
            $"/Admin/Users/Edit/{createdUser.Id}",
            editToken,
            ("FullName", "Audit Renamed"),
            ("Email", email),
            ("Role", AppRoles.Sales),
            ("NewPassword", resetPassword));
        Assert.Equal(HttpStatusCode.Redirect, editedResponse.StatusCode);

        var listToken = await GetAntiforgeryTokenAsync("/Admin/Users");
        var deactivated = await PostFormAsync($"/Admin/Users/Deactivate/{createdUser.Id}", listToken);
        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);

        var (_, afterDeactivateHtml) = await GetHtmlAsync("/Admin/Users");
        var activateToken = ExtractAntiforgeryToken(afterDeactivateHtml);
        var reactivated = await PostFormAsync($"/Admin/Users/Activate/{createdUser.Id}", activateToken);
        Assert.Equal(HttpStatusCode.Redirect, reactivated.StatusCode);

        Db.ChangeTracker.Clear();
        var admin = await Db.Users.SingleAsync(user => user.Email == MyERPWebFactory.AdminEmail);
        var updatedUser = await Db.Users.SingleAsync(user => user.Email == email);
        var logs = await AuditLogsAsync();

        var userLogs = logs
            .Where(entry => entry.EntityName == "User" && entry.EntityID == createdUser.Id)
            .ToList();

        Assert.Equal(
            ["Created user", "Updated user", "Reset user password", "Deactivated user", "Reactivated user"],
            userLogs.Select(entry => entry.Action).ToArray());
        Assert.All(userLogs, entry =>
        {
            Assert.Equal(admin.Id, entry.UserID);
            Assert.Equal(MyERPWebFactory.AdminEmail, entry.UserName);
        });

        Assert.Contains(email, userLogs[0].NewValues);
        Assert.Contains("Audit Managed", userLogs[0].NewValues);
        Assert.Contains("\"FullName\":\"Audit Managed\"", userLogs[1].OldValues);
        Assert.Contains("\"FullName\":\"Audit Renamed\"", userLogs[1].NewValues);
        Assert.Null(userLogs[2].OldValues);
        Assert.Null(userLogs[2].NewValues);

        var serialized = string.Join("\n", logs.Select(entry => $"{entry.OldValues}\n{entry.NewValues}"));
        Assert.DoesNotContain(startingPassword, serialized);
        Assert.DoesNotContain(resetPassword, serialized);
        if (!string.IsNullOrEmpty(initialHash))
        {
            Assert.DoesNotContain(initialHash, serialized);
        }

        if (!string.IsNullOrEmpty(initialStamp))
        {
            Assert.DoesNotContain(initialStamp, serialized);
        }

        if (!string.IsNullOrEmpty(updatedUser.PasswordHash))
        {
            Assert.DoesNotContain(updatedUser.PasswordHash, serialized);
        }

        if (!string.IsNullOrEmpty(updatedUser.SecurityStamp))
        {
            Assert.DoesNotContain(updatedUser.SecurityStamp, serialized);
        }
    }

    [Fact]
    public async Task Deactivated_Account_Failed_SignIn_Records_The_Locked_Reason()
    {
        var email = $"audit-locked-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Audit Locked", email, UserPassword, AppRoles.Cashier);

        var token = await GetAntiforgeryTokenAsync("/Admin/Users");
        var deactivated = await PostFormAsync($"/Admin/Users/Deactivate/{user.Id}", token);
        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);

        await ClearAuditLogAsync();
        using var client = CreateClient();
        var response = await PostLoginAsync(client, email, UserPassword);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var failed = Assert.Single(await AuditLogsAsync(), entry => entry.Action == "Sign-in failed");
        Assert.Equal(user.Id, failed.EntityID);
        Assert.Equal(email, failed.UserName);
        Assert.Contains("Account locked or deactivated", failed.NewValues);
        Assert.DoesNotContain(UserPassword, failed.NewValues ?? string.Empty);
    }
}

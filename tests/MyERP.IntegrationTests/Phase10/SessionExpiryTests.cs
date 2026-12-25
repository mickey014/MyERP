using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Per-user access expiry, forced sign-out, and Session Ended flow.</summary>
public class SessionExpiryTests : Phase10TestBase
{
    public SessionExpiryTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Admin_Can_Set_A_Future_Access_Expiry_Through_The_Edit_Form()
    {
        var email = $"expiry-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Expiry User", email, UserPassword, AppRoles.Cashier);
        var localExpiry = DateTime.Now.AddHours(2);
        var expiryInput = localExpiry.ToString("yyyy-MM-ddTHH:mm");

        var token = await GetAntiforgeryTokenAsync($"/Admin/Users/Edit/{user.Id}");
        var response = await PostFormAsync(
            $"/Admin/Users/Edit/{user.Id}",
            token,
            ("FullName", "Expiry User"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("NewPassword", string.Empty),
            ("AccessExpiresAtLocal", expiryInput));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Admin/Users", GetRedirectPath(response));

        var updated = (await FindUserAsync(email))!;
        Assert.NotNull(updated.AccessExpiresAtUtc);
        var expectedUtc = DateTime.SpecifyKind(localExpiry, DateTimeKind.Local).ToUniversalTime();
        Assert.True(Math.Abs((updated.AccessExpiresAtUtc!.Value - expectedUtc).TotalMinutes) < 1,
            $"Expected about {expectedUtc:O}, got {updated.AccessExpiresAtUtc:O}.");

        var (_, listHtml) = await GetHtmlAsync("/Admin/Users");
        Assert.Contains("Access expires", listHtml);
        Assert.Contains(localExpiry.ToString("yyyy-MM-dd HH:mm"), listHtml);
    }

    [Fact]
    public async Task Setting_A_Past_Expiry_Is_Rejected()
    {
        var email = $"past-expiry-{Guid.NewGuid():N}@example.com";
        var (_, formHtml) = await GetHtmlAsync("/Admin/Users/Create");
        var token = ExtractAntiforgeryToken(formHtml);
        var past = DateTime.Now.AddMinutes(-10).ToString("yyyy-MM-ddTHH:mm");

        var response = await PostFormAsync(
            "/Admin/Users/Create",
            token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("FullName", "Past Expiry"),
            ("Email", email),
            ("Role", AppRoles.Cashier),
            ("Password", UserPassword),
            ("AccessExpiresAtLocal", past));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("The access expiry must be in the future.", await response.Content.ReadAsStringAsync());
        Assert.Null(await FindUserAsync(email));
    }

    [Fact]
    public async Task Deactivation_Immediately_Rejects_An_Existing_Session()
    {
        var email = $"kick-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Kick Me", email, UserPassword, AppRoles.Cashier);

        using var userClient = CreateClient();
        await SignInAsync(userClient, email, UserPassword);
        var (beforeStatus, _) = await GetHtmlAsync(userClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, beforeStatus);

        var token = await GetAntiforgeryTokenAsync("/Admin/Users");
        var deactivated = await PostFormAsync($"/Admin/Users/Deactivate/{user.Id}", token);
        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);

        var after = await userClient.GetAsync("/Modules");
        AssertRedirectsToLogin(after);

        using var statusRequest = new HttpRequestMessage(HttpMethod.Get, "/Account/SessionStatus");
        statusRequest.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var status = await userClient.SendAsync(statusRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, status.StatusCode);
    }

    [Fact]
    public async Task Expired_Account_Is_Deactivated_By_The_Sweeper_And_Signed_Out()
    {
        var email = $"sweep-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Sweep Me", email, UserPassword, AppRoles.Cashier);

        using var userClient = CreateClient();
        await SignInAsync(userClient, email, UserPassword);
        var (beforeStatus, _) = await GetHtmlAsync(userClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, beforeStatus);

        user.AccessExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        ApplicationUser? deactivated = null;
        var deadline = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < deadline)
        {
            Db.ChangeTracker.Clear();
            var current = await Db.Users.AsNoTracking().SingleAsync(candidate => candidate.Id == user.Id);
            if (current.LockoutEnd.HasValue && current.LockoutEnd.Value > DateTimeOffset.UtcNow)
            {
                deactivated = current;
                break;
            }

            await Task.Delay(150);
        }

        Assert.NotNull(deactivated);
        Assert.True(await Db.AuditLogs.AnyAsync(entry =>
            entry.Action == "Deactivated user (access expired)" && entry.EntityID == user.Id));

        var after = await userClient.GetAsync("/Modules");
        AssertRedirectsToLogin(after);
    }

    [Fact]
    public async Task Reactivating_An_Expired_User_Clears_The_Expiry()
    {
        var email = $"reactivate-expiry-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Expired Reactivate", email, UserPassword, AppRoles.Cashier);
        user.AccessExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var deadline = DateTime.UtcNow.AddSeconds(8);
        while (DateTime.UtcNow < deadline)
        {
            Db.ChangeTracker.Clear();
            var current = await Db.Users.AsNoTracking().SingleAsync(candidate => candidate.Id == user.Id);
            if (current.LockoutEnd.HasValue && current.LockoutEnd.Value > DateTimeOffset.UtcNow)
            {
                break;
            }

            await Task.Delay(150);
        }

        var token = await GetAntiforgeryTokenAsync("/Admin/Users");
        var activated = await PostFormAsync($"/Admin/Users/Activate/{user.Id}", token);
        Assert.Equal(HttpStatusCode.Redirect, activated.StatusCode);

        var reactivated = (await FindUserAsync(email))!;
        Assert.Null(reactivated.AccessExpiresAtUtc);
        Assert.True(reactivated.LockoutEnd is null || reactivated.LockoutEnd <= DateTimeOffset.UtcNow);

        using var allowedClient = CreateClient();
        await SignInAsync(allowedClient, email, UserPassword);
        var (status, _) = await GetHtmlAsync(allowedClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);
    }

    [Fact]
    public async Task SessionEnded_Signs_Out_And_Shows_The_Generic_Message()
    {
        var response = await Client.GetAsync("/Account/SessionEnded");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", GetRedirectPath(response));
        Assert.Contains("sessionEnded=True", response.Headers.Location?.OriginalString);

        var after = await Client.GetAsync("/Modules");
        AssertRedirectsToLogin(after);

        var (status, html) = await GetHtmlAsync(AnonymousClient, "/Account/Login?sessionEnded=true");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Session Ended", html);
    }

    [Fact]
    public async Task SessionStatus_Requires_Authentication()
    {
        var signedIn = await Client.GetAsync("/Account/SessionStatus");
        Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);

        using var anonymousRequest = new HttpRequestMessage(HttpMethod.Get, "/Account/SessionStatus");
        anonymousRequest.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var anonymous = await AnonymousClient.SendAsync(anonymousRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task SignalR_Negotiate_Requires_Authentication_And_Succeeds_When_Signed_In()
    {
        using var anonymousRequest = new HttpRequestMessage(HttpMethod.Post, "/hubs/session/negotiate?negotiateVersion=1");
        anonymousRequest.Headers.Add("X-Requested-With", "XMLHttpRequest");
        var anonymous = await AnonymousClient.SendAsync(anonymousRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var signedIn = await Client.PostAsync("/hubs/session/negotiate?negotiateVersion=1", content: null);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        using var json = JsonDocument.Parse(await signedIn.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("connectionToken", out var token));
        Assert.False(string.IsNullOrWhiteSpace(token.GetString()));
    }
}


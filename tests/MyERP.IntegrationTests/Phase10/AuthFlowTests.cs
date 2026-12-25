using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Identity;
using MyERP.Infrastructure.Persistence;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Phase 10: sign-in, lockout, remembered email, session endpoints, and password change.</summary>
public class AuthFlowTests : Phase10TestBase
{
    public AuthFlowTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Anonymous_Visitor_Sees_The_Login_Page()
    {
        var (status, html) = await GetHtmlAsync(AnonymousClient, "/Account/Login");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Sign in", html);
        Assert.Contains("Use your MyERP account.", html);
        Assert.DoesNotContain("Sign in with Microsoft", html);
    }

    [Fact]
    public async Task Entra_Routes_Are_Harmless_When_Entra_Is_Disabled()
    {
        var token = await GetAntiforgeryTokenAsync(AnonymousClient, "/Account/Login");
        var login = await PostFormAsync(AnonymousClient, "/Account/EntraLogin", token);

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal("/Account/Login", login.Headers.Location?.OriginalString);

        var callback = await AnonymousClient.GetAsync("/Account/EntraCallback");

        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal("/Account/Login", callback.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("/css/site.css", "text/css")]
    [InlineData("/css/auth.css", "text/css")]
    [InlineData("/js/site.js", "javascript")]
    public async Task Login_Page_Static_Assets_Are_Served_To_Anonymous_Visitors(
        string path, string expectedContentType)
    {
        var response = await AnonymousClient.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedContentType, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task SignedIn_Visitor_Visiting_Login_Is_Redirected_To_Modules()
    {
        var response = await Client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Modules", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("/Modules")]
    [InlineData("/POS")]
    [InlineData("/CRM")]
    [InlineData("/Admin/Users")]
    [InlineData("/Account/ChangePassword")]
    public async Task Protected_Pages_Redirect_Anonymous_Visitors_To_Login(string path)
    {
        var response = await AnonymousClient.GetAsync(path);

        AssertRedirectsToLogin(response);
    }

    [Fact]
    public async Task Mobile_Page_Layout_Shows_SignedIn_User_And_Logout()
    {
        var (status, html) = await GetHtmlAsync("/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("System Administrator", html);
        Assert.Contains("/Account/Logout", html);
        Assert.Contains("Change password", html);
    }

    [Fact]
    public async Task Invalid_Credentials_Use_One_Generic_Message()
    {
        var wrongPassword = await PostLoginAsync(
            AnonymousClient, MyERPWebFactory.AdminEmail, "WrongPassword1!");
        var unknownEmail = await PostLoginAsync(
            AnonymousClient, "nobody@example.com", "WrongPassword1!");

        Assert.Equal(HttpStatusCode.OK, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknownEmail.StatusCode);

        var wrongHtml = await wrongPassword.Content.ReadAsStringAsync();
        var unknownHtml = await unknownEmail.Content.ReadAsStringAsync();
        Assert.Contains("Invalid email or password.", wrongHtml);
        Assert.Contains("Invalid email or password.", unknownHtml);
    }

    [Fact]
    public async Task Five_Failed_Attempts_Lock_The_Account()
    {
        var email = $"lockout-{Guid.NewGuid():N}@example.com";
        await CreateUserAsync("Lockout User", email, UserPassword, "Cashier");

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var failed = await PostLoginAsync(AnonymousClient, email, "WrongPassword1!");
            Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
            Assert.Contains(
                "Invalid email or password.",
                await failed.Content.ReadAsStringAsync());
        }

        var locked = await PostLoginAsync(AnonymousClient, email, "WrongPassword1!");
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        Assert.Contains(
            "This account is locked or deactivated.",
            await locked.Content.ReadAsStringAsync());

        Db.ChangeTracker.Clear();
        var userManager = (UserManager<ApplicationUser>)Services.GetService(typeof(UserManager<ApplicationUser>))!;
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await userManager.IsLockedOutAsync(user!));
    }

    [Fact]
    public async Task Deactivated_Account_Cannot_Sign_In()
    {
        var email = $"inactive-{Guid.NewGuid():N}@example.com";
        var user = await CreateUserAsync("Inactive User", email, UserPassword, "Cashier");
        var userManager = (UserManager<ApplicationUser>)Services.GetService(typeof(UserManager<ApplicationUser>))!;
        await userManager.SetLockoutEnabledAsync(user, true);
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        var response = await PostLoginAsync(AnonymousClient, email, UserPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "This account is locked or deactivated.",
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Local_ReturnUrl_Is_Honoured_And_External_ReturnUrl_Is_Not()
    {
        using var localClient = CreateClient();
        var local = await PostLoginAsync(
            localClient,
            MyERPWebFactory.AdminEmail,
            MyERPWebFactory.AdminPassword,
            returnUrl: "/CRM/Customers");

        Assert.Equal(HttpStatusCode.Redirect, local.StatusCode);
        Assert.Equal("/CRM/Customers", local.Headers.Location?.OriginalString);

        using var externalClient = CreateClient();
        var external = await PostLoginAsync(
            externalClient,
            MyERPWebFactory.AdminEmail,
            MyERPWebFactory.AdminPassword,
            returnUrl: "https://evil.example/phish");

        Assert.Equal(HttpStatusCode.Redirect, external.StatusCode);
        Assert.Equal("/Modules", external.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task RememberMe_Stores_Only_The_Email_And_Prefills_Next_Time()
    {
        var email = $"remember-{Guid.NewGuid():N}@example.com";
        await CreateUserAsync("Remember User", email, UserPassword, "Cashier");

        using var client = CreateClient();
        var login = await PostLoginAsync(client, email, UserPassword, rememberMe: true);

        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var setCookies = login.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.ToList()
            : [];
        var remembered = Assert.Single(setCookies, cookie => cookie.StartsWith("erp_remembered_email="));
        var encodedValue = remembered.Split(';', 2)[0].Split('=', 2)[1];
        Assert.Equal(email, Uri.UnescapeDataString(encodedValue));
        Assert.Contains("httponly", remembered, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(UserPassword, remembered);

        await SignOutAsync(client);

        var (status, html) = await GetHtmlAsync(client, "/Account/Login");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(email, html);
        Assert.Contains("checked=\"checked\"", html);
    }

    [Fact]
    public async Task Signing_In_Without_RememberMe_Clears_The_Remembered_Email()
    {
        var email = $"forget-{Guid.NewGuid():N}@example.com";
        await CreateUserAsync("Forget User", email, UserPassword, "Cashier");

        using var client = CreateClient();
        await PostLoginAsync(client, email, UserPassword, rememberMe: true);
        await SignOutAsync(client);

        var login = await PostLoginAsync(client, email, UserPassword, rememberMe: false);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var setCookies = login.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.ToList()
            : [];
        Assert.Contains(setCookies, cookie =>
            cookie.StartsWith("erp_remembered_email=")
            && cookie.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Logout_Signs_The_User_Out()
    {
        var token = await GetAntiforgeryTokenAsync("/Modules");

        var response = await PostFormAsync("/Account/Logout", token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.OriginalString);

        var after = await Client.GetAsync("/Modules");
        AssertRedirectsToLogin(after);
    }

    [Fact]
    public async Task TimedOut_Signs_Out_And_Shows_The_Inactivity_Notice()
    {
        var response = await Client.GetAsync("/Account/TimedOut");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", GetRedirectPath(response));
        Assert.Contains("timedOut=True", response.Headers.Location?.OriginalString);

        var after = await Client.GetAsync("/Modules");
        AssertRedirectsToLogin(after);

        var (status, html) = await GetHtmlAsync(Client, "/Account/Login?timedOut=true");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("signed out after 3 minutes of inactivity", html);
    }

    [Fact]
    public async Task KeepAlive_Returns_NoContent_When_Signed_In()
    {
        var response = await Client.GetAsync("/Account/KeepAlive");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task KeepAlive_Answers_Unauthorized_To_An_Expired_Ajax_Session()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/Account/KeepAlive");
        request.Headers.Add("X-Requested-With", "XMLHttpRequest");

        var response = await AnonymousClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_Refreshes_The_Session_And_Replaces_The_Password()
    {
        var email = $"change-{Guid.NewGuid():N}@example.com";
        await CreateUserAsync("Change User", email, UserPassword, "Cashier");

        using var client = CreateClient();
        await SignInAsync(client, email, UserPassword);

        var token = await GetAntiforgeryTokenAsync(client, "/Account/ChangePassword");
        var changed = await PostFormAsync(
            client,
            "/Account/ChangePassword",
            token,
            ("CurrentPassword", UserPassword),
            ("NewPassword", "NewPassw0rd!"),
            ("ConfirmPassword", "NewPassw0rd!"));

        Assert.Equal(HttpStatusCode.Redirect, changed.StatusCode);
        Assert.Equal("/Modules", changed.Headers.Location?.OriginalString);

        var (status, _) = await GetHtmlAsync(client, "/Modules");
        Assert.Equal(HttpStatusCode.OK, status);

        await SignOutAsync(client);

        using var oldClient = CreateClient();
        var oldPassword = await PostLoginAsync(oldClient, email, UserPassword);
        Assert.Equal(HttpStatusCode.OK, oldPassword.StatusCode);
        Assert.Contains("Invalid email or password.", await oldPassword.Content.ReadAsStringAsync());

        using var newClient = CreateClient();
        await SignInAsync(newClient, email, "NewPassw0rd!");
        var (newStatus, _) = await GetHtmlAsync(newClient, "/Modules");
        Assert.Equal(HttpStatusCode.OK, newStatus);
    }

    [Fact]
    public async Task AccessDenied_Is_Anonymous_And_Renders_A_Friendly_Message()
    {
        var (status, html) = await GetHtmlAsync(AnonymousClient, "/Account/AccessDenied");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("You don&#x27;t have access to that", html);
        Assert.Contains("ask an administrator", html);
    }
}

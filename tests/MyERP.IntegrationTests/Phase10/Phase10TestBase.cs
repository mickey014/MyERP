using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Infrastructure.Persistence;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Shared account setup for Phase 10 sign-in, authorization, and Admin Users tests.</summary>
public abstract class Phase10TestBase : IntegrationTestBase
{
    protected const string UserPassword = "Passw0rd!";

    protected Phase10TestBase(MyERPWebFactory factory) : base(factory)
    {
    }

    protected async Task<HttpClient> SignInAsAsync(string role, string emailPrefix = "user")
    {
        var email = $"{emailPrefix}-{Guid.NewGuid():N}@example.com";
        await CreateUserAsync($"Test {role}", email, UserPassword, role);

        var client = CreateClient();
        await SignInAsync(client, email, UserPassword);
        return client;
    }

    protected async Task<HttpResponseMessage> PostLoginAsync(
        HttpClient client,
        string email,
        string password,
        bool rememberMe = false,
        string? returnUrl = null)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        return await PostFormAsync(
            client,
            "/Account/Login",
            token,
            ("Email", email),
            ("Password", password),
            ("RememberMe", rememberMe ? "true" : "false"),
            ("ReturnUrl", returnUrl));
    }

    protected async Task<ApplicationUser?> FindUserAsync(string email)
    {
        Db.ChangeTracker.Clear();
        return await Db.Users.SingleOrDefaultAsync(user => user.Email == email);
    }

    protected static void AssertRedirectsToLogin(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", GetRedirectPath(response));
    }

    protected static void AssertRedirectsToAccessDenied(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", GetRedirectPath(response));
    }

    protected static string GetRedirectPath(HttpResponseMessage response)
    {
        var location = response.Headers.Location;
        Assert.NotNull(location);
        return location!.IsAbsoluteUri
            ? location.AbsolutePath
            : location.OriginalString.Split('?', 2)[0];
    }
}

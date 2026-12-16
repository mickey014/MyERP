using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Seeding;

namespace MyERP.IntegrationTests.Infrastructure;

/// <summary>
/// Shared plumbing for HTTP-level integration tests: a cookie-aware client,
/// a throwaway InMemory database reseeded before every test, and helpers for
/// the antiforgery-protected form/JSON endpoints. <see cref="Client"/> is
/// signed in as the seeded Administrator; <see cref="AnonymousClient"/> has an
/// empty cookie jar for sign-in, redirect, and authorization tests.
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<MyERPWebFactory>, IAsyncLifetime
{
    private static readonly Regex NamedTokenRegex = new(
        "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex AnyTokenRegex = new(
        "<input[^>]*value=\"(?<token>[^\"]+)\"[^>]*name=\"__RequestVerificationToken\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly MyERPWebFactory factory;
    private IServiceScope? scope;

    protected IntegrationTestBase(MyERPWebFactory factory)
    {
        this.factory = factory;
    }

    /// <summary>Signed in as the seeded Administrator by default.</summary>
    protected HttpClient Client { get; private set; } = null!;

    /// <summary>A separate client with no cookies, for anonymous flows.</summary>
    protected HttpClient AnonymousClient { get; private set; } = null!;

    protected ApplicationDbContext Db { get; private set; } = null!;

    protected IServiceProvider Services => scope!.ServiceProvider;

    public async Task InitializeAsync()
    {
        AnonymousClient = CreateClient();
        Client = CreateClient();

        scope = factory.Services.CreateScope();
        Db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // A clean schema plus the HasData lookups for every test.
        await Db.Database.EnsureDeletedAsync();
        await Db.Database.EnsureCreatedAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();

        Db.ChangeTracker.Clear();

        await SignInAsync(Client, MyERPWebFactory.AdminEmail, MyERPWebFactory.AdminPassword);
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        AnonymousClient.Dispose();
        scope?.Dispose();
        return Task.CompletedTask;
    }

    // ------------------------------------------------------------------
    // Authentication helpers
    // ------------------------------------------------------------------

    protected HttpClient CreateClient()
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("http://localhost")
        });
    }

    protected async Task SignInAsync(
        HttpClient client,
        string email,
        string password,
        bool rememberMe = false,
        string? returnUrl = null)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");

        var fields = new List<(string Key, string? Value)>
        {
            ("Email", email),
            ("Password", password),
            ("RememberMe", rememberMe ? "true" : "false"),
            ("ReturnUrl", returnUrl)
        };

        var response = await PostFormAsync(client, "/Account/Login", token, fields.ToArray());
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    protected async Task SignOutAsync(HttpClient client)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/Modules");
        var response = await PostFormAsync(client, "/Account/Logout", token);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    protected async Task<ApplicationUser> CreateUserAsync(
        string fullName,
        string email,
        string password,
        string role)
    {
        var userManager = Services.GetRequiredService<UserManager<ApplicationUser>>();

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName
        };

        var created = await userManager.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));

        var roleResult = await userManager.AddToRoleAsync(user, role);
        Assert.True(roleResult.Succeeded, string.Join("; ", roleResult.Errors.Select(e => e.Description)));

        return user;
    }

    // ------------------------------------------------------------------
    // Read helpers
    // ------------------------------------------------------------------

    protected async Task<HttpResponseMessage> GetAsync(string path)
    {
        return await Client.GetAsync(path);
    }

    protected async Task<(HttpStatusCode Status, string Html)> GetHtmlAsync(string path)
    {
        return await GetHtmlAsync(Client, path);
    }

    protected async Task<(HttpStatusCode Status, string Html)> GetHtmlAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, html);
    }

    /// <summary>Reads the antiforgery cookie + token from a page that renders a form.</summary>
    protected async Task<string> GetAntiforgeryTokenAsync(string path)
    {
        return await GetAntiforgeryTokenAsync(Client, path);
    }

    protected async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        var (status, html) = await GetHtmlAsync(client, path);
        Assert.Equal(HttpStatusCode.OK, status);

        return ExtractAntiforgeryToken(html);
    }

    protected static string ExtractAntiforgeryToken(string html)
    {
        var match = NamedTokenRegex.Match(html);

        if (!match.Success)
        {
            match = AnyTokenRegex.Match(html);
        }

        Assert.True(match.Success, "No antiforgery token was rendered on the page.");
        return match.Groups["token"].Value;
    }

    // ------------------------------------------------------------------
    // Write helpers
    // ------------------------------------------------------------------

    protected async Task<HttpResponseMessage> PostFormAsync(
        string path,
        string antiforgeryToken,
        params (string Key, string? Value)[] fields)
    {
        return await PostFormAsync(Client, path, antiforgeryToken, fields);
    }

    protected async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        string antiforgeryToken,
        params (string Key, string? Value)[] fields)
    {
        var pairs = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", antiforgeryToken)
        };

        foreach (var (key, value) in fields)
        {
            pairs.Add(new KeyValuePair<string, string>(key, value ?? string.Empty));
        }

        return await client.PostAsync(path, new FormUrlEncodedContent(pairs));
    }

    protected async Task<HttpResponseMessage> PostJsonAsync<T>(
        string path,
        T body,
        string antiforgeryToken)
    {
        return await PostJsonAsync(Client, path, body, antiforgeryToken);
    }

    protected async Task<HttpResponseMessage> PostJsonAsync<T>(
        HttpClient client,
        string path,
        T body,
        string antiforgeryToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };

        request.Headers.Add("X-CSRF-TOKEN", antiforgeryToken);

        return await client.SendAsync(request);
    }
}

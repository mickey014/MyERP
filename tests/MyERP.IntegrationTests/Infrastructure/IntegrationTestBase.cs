using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Seeding;

namespace MyERP.IntegrationTests.Infrastructure;

/// <summary>
/// Shared plumbing for HTTP-level integration tests: a cookie-aware client,
/// a throwaway InMemory database reseeded before every test, and helpers for
/// the antiforgery-protected form/JSON endpoints.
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

    protected HttpClient Client { get; private set; } = null!;

    protected ApplicationDbContext Db { get; private set; } = null!;

    protected IServiceProvider Services => scope!.ServiceProvider;

    public async Task InitializeAsync()
    {
        Client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("http://localhost")
        });

        scope = factory.Services.CreateScope();
        Db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // A clean schema plus the HasData lookups for every test.
        await Db.Database.EnsureDeletedAsync();
        await Db.Database.EnsureCreatedAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();

        Db.ChangeTracker.Clear();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        scope?.Dispose();
        return Task.CompletedTask;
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
        var response = await Client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        return (response.StatusCode, html);
    }

    /// <summary>Reads the antiforgery cookie + token from a page that renders a form.</summary>
    protected async Task<string> GetAntiforgeryTokenAsync(string path)
    {
        var (status, html) = await GetHtmlAsync(path);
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
        var pairs = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", antiforgeryToken)
        };

        foreach (var (key, value) in fields)
        {
            pairs.Add(new KeyValuePair<string, string>(key, value ?? string.Empty));
        }

        return await Client.PostAsync(path, new FormUrlEncodedContent(pairs));
    }

    protected async Task<HttpResponseMessage> PostJsonAsync<T>(
        string path,
        T body,
        string antiforgeryToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(body)
        };

        request.Headers.Add("X-CSRF-TOKEN", antiforgeryToken);

        return await Client.SendAsync(request);
    }
}

using System.Net;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Phase 10: friendly 403/404/500 error pages.</summary>
public class ErrorPagesTests : IntegrationTestBase
{
    public ErrorPagesTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("/Error/403", "You don&#x27;t have access to that")]
    [InlineData("/Error/404", "Page not found")]
    [InlineData("/Error/500", "Something went wrong")]
    [InlineData("/Error/418", "That didn&#x27;t work")]
    public async Task Error_Code_Pages_Render_The_Mapped_Message(string path, string expected)
    {
        var (status, html) = await GetHtmlAsync(AnonymousClient, path);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(expected, html);
    }

    [Fact]
    public async Task Unknown_Url_Redirects_Anonymous_Visitors_To_Login()
    {
        var response = await AnonymousClient.GetAsync("/this-page-does-not-exist");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Unknown_Url_Shows_The_Friendly_404_Page_When_Signed_In()
    {
        var (status, html) = await GetHtmlAsync("/this-page-does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains("Page not found", html);
    }
}

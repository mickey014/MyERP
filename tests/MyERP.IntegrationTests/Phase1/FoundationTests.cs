using System.Net;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase1;

/// <summary>Phase 1: the app starts, the layout renders, and the launcher works.</summary>
public class FoundationTests : IntegrationTestBase
{
    public FoundationTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Home_Redirects_To_Module_Launcher()
    {
        var response = await GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Modules", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Module_Launcher_Renders_Enabled_Modules()
    {
        var (status, html) = await GetHtmlAsync("/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("POS System", html);
        Assert.Contains("CRM System", html);
        Assert.Contains("Coming Soon", html);
    }

    [Fact]
    public async Task Module_Launcher_Uses_Shared_Layout()
    {
        var (status, html) = await GetHtmlAsync("/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("MyERP", html);
    }
}

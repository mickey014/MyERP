using System.Net;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase2;

/// <summary>Phase 2: POS and CRM shells and their placeholder routes render.</summary>
public class ModuleShellTests : IntegrationTestBase
{
    public ModuleShellTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Pos_Dashboard_Renders()
    {
        var (status, html) = await GetHtmlAsync("/POS");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("POS Dashboard", html);
    }

    [Fact]
    public async Task Crm_Dashboard_Renders()
    {
        var (status, html) = await GetHtmlAsync("/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("CRM Dashboard", html);
    }

    [Fact]
    public async Task Crm_Customers_Page_Renders()
    {
        var (status, html) = await GetHtmlAsync("/CRM/Customers");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Maria Santos", html);
        Assert.Contains("Add Customer", html);
    }

    [Theory]
    [InlineData("/CRM/Leads", "Leads")]
    [InlineData("/CRM/Opportunities", "Opportunities")]
    [InlineData("/CRM/Activities", "Activities")]
    [InlineData("/CRM/FollowUps", "Follow-ups")]
    public async Task Crm_Placeholder_Pages_Render(string path, string title)
    {
        var (status, html) = await GetHtmlAsync(path);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(title, html);
    }
}

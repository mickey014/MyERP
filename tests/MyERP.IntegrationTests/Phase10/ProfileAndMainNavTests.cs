using System.Net;
using System.Text.RegularExpressions;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>
/// The User Profile page groups module shortcuts by area, and the top navbar's
/// "Modules" dropdown exposes each module's features as a nested submenu.
/// </summary>
public class ProfileAndMainNavTests : Phase10TestBase
{
    public ProfileAndMainNavTests(MyERPWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Profile_Page_Requires_Sign_In()
    {
        var response = await AnonymousClient.GetAsync("/Account/Profile");

        AssertRedirectsToLogin(response);
    }

    [Theory]
    [InlineData(AppRoles.Administrator, true, true)]
    [InlineData(AppRoles.Manager, false, true)]
    [InlineData(AppRoles.Cashier, false, false)]
    [InlineData(AppRoles.Sales, false, false)]
    [InlineData(AppRoles.CrmUser, false, false)]
    public async Task Profile_Page_Groups_Module_Links_By_Role(
        string role,
        bool seesAdmin,
        bool seesReports)
    {
        using var client = await SignInAsAsync(role);

        var (status, html) = await GetHtmlAsync(client, "/Account/Profile");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("User &amp; Access Management", html);
        Assert.Contains("/Account/ChangePassword", html);
        Assert.Equal(seesAdmin, html.Contains("/Admin/Users"));
        Assert.Equal(seesAdmin, html.Contains("Security &amp; Monitoring"));
        Assert.Equal(seesAdmin, html.Contains("/Admin/AuditLog"));
        Assert.Equal(seesReports, html.Contains("Data Management"));
        Assert.Equal(seesReports, html.Contains("href=\"/Reports\""));
    }

    [Theory]
    [InlineData(AppRoles.Administrator, true, true, true, true)]
    [InlineData(AppRoles.Manager, true, true, true, true)]
    [InlineData(AppRoles.Cashier, true, true, false, false)]
    [InlineData(AppRoles.Sales, true, true, false, true)]
    [InlineData(AppRoles.CrmUser, false, true, false, true)]
    public async Task Main_Nav_Modules_Dropdown_Lists_Features_By_Role(
        string role,
        bool hasPos,
        bool hasCrm,
        bool posManage,
        bool crmFull)
    {
        using var client = await SignInAsAsync(role);

        var (status, html) = await GetHtmlAsync(client, "/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        var nav = MainNavBlock(html);

        Assert.Contains("main-nav__menu", nav);
        Assert.Equal(hasPos, nav.Contains("POS System"));
        Assert.Equal(hasCrm, nav.Contains("CRM System"));

        // POS feature submenu: management links only for roles with PosManage.
        Assert.Equal(hasPos, nav.Contains("href=\"/POS/Terminal\""));
        Assert.Equal(hasPos, nav.Contains("href=\"/POS/Sales\""));
        Assert.Equal(hasPos && posManage, nav.Contains("href=\"/POS/Products\""));
        Assert.Equal(hasPos && posManage, nav.Contains("href=\"/POS/Inventory\""));

        // CRM feature submenu: full-CRM links only for CrmFull roles.
        Assert.Equal(hasCrm, nav.Contains("href=\"/CRM/Customers\""));
        Assert.Equal(hasCrm && crmFull, nav.Contains("href=\"/CRM/Leads\""));
        Assert.Equal(hasCrm && crmFull, nav.Contains("href=\"/CRM/FollowUps\""));

        // Reports and Users moved to the profile page, not the main nav.
        Assert.DoesNotContain("href=\"/Reports\"", nav);
        Assert.DoesNotContain("/Admin/Users", nav);

        // POS and CRM are only reachable through the Modules dropdown, not as
        // separate top-level nav links.
        var topLevelLinks = Regex.Matches(nav, "<a class=\"nav-link[^\"]*\" href=\"(?<url>[^\"]+)\"")
            .Select(match => match.Groups["url"].Value)
            .ToList();
        Assert.DoesNotContain("/POS", topLevelLinks);
        Assert.DoesNotContain("/CRM", topLevelLinks);
    }

    [Fact]
    public async Task Main_Nav_Modules_Dropdown_Highlights_The_Current_Feature()
    {
        var (status, html) = await GetHtmlAsync(Client, "/POS/Terminal");

        Assert.Equal(HttpStatusCode.OK, status);
        var nav = MainNavBlock(html);

        Assert.Matches(
            "class=\"dropdown-item is-active\" href=\"/POS/Terminal\"",
            nav);
        Assert.DoesNotContain("class=\"dropdown-item is-active\" href=\"/POS/Sales\"", nav);
    }

    /// <summary>The left-hand main nav list, stopping before the right-hand user menu.</summary>
    private static string MainNavBlock(string html)
    {
        var start = html.IndexOf("main-nav-links", StringComparison.Ordinal);
        var end = html.IndexOf("ms-lg-auto", start, StringComparison.Ordinal);

        Assert.True(start >= 0 && end > start, "Could not find the main navigation block.");
        return html[start..end];
    }
}

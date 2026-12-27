using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using MyERP.Domain.Common;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase12;

/// <summary>
/// Phase 12: the Reports module shell, rendered report pages, role-restricted
/// access, and the shared date-range normalization used by the HTML pages.
/// </summary>
public class ReportsPagesAndAccessTests : Phase12TestBase
{
    public ReportsPagesAndAccessTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private static string Money(decimal amount)
        => "\u20b1" + amount.ToString("N2");

    [Fact]
    public async Task Overview_Renders_A_Card_For_Every_Report()
    {
        var (status, html) = await GetHtmlAsync("/Reports");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("How the business is doing", html);
        Assert.Contains("href=\"/Reports/Sales\"", html);
        Assert.Contains("href=\"/Reports/Inventory\"", html);
        Assert.Contains("href=\"/Reports/Pipeline\"", html);
        Assert.Contains("href=\"/Reports/Customers\"", html);
    }

    [Fact]
    public async Task Sales_Page_Renders_Seeded_Sale_With_Print_And_Export_Controls()
    {
        var today = BusinessTime.Today;
        var from = today.AddDays(-29);

        var (status, html) = await GetHtmlAsync("/Reports/Sales");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        Assert.Contains("Sales report", decoded);
        Assert.Contains("How net sales add up", decoded);
        Assert.Contains("Sales by day", decoded);
        Assert.Contains("By payment method", decoded);
        Assert.Contains("Top products by revenue", decoded);
        Assert.Contains("By cashier", decoded);

        Assert.Equal(Money(190m), StatValue(html, "Net sales"));
        Assert.Equal("1", StatValue(html, "Transactions"));
        Assert.Equal(Money(190m), StatValue(html, "Average sale"));
        Assert.Equal(Money(0m), StatValue(html, "Refunds"));

        // The demo sale tendered P200 cash for a P190 sale; the P10 change is
        // taken off Cash, so the method shows P190 rather than P200.
        Assert.Contains("Cash", decoded);
        Assert.Contains(Money(190m), decoded);
        Assert.DoesNotContain(Money(200m), decoded);

        Assert.Contains("Cola 1.5L", decoded);
        Assert.Contains("Potato Chips 50g", decoded);
        Assert.Contains("2 sold", decoded);
        Assert.Contains("3 sold", decoded);
        Assert.Contains("Before returns.", decoded);
        Assert.Contains("Unknown", decoded);
        Assert.Contains("1 sale", decoded);

        Assert.Contains("Export CSV", html);
        Assert.Contains("onclick=\"window.print()\"", html);
        Assert.Contains("Today", decoded);
        Assert.Contains("Last 7 days", decoded);
        Assert.Contains("Last 30 days", decoded);
        Assert.Contains("This month", decoded);
        Assert.Contains("Last month", decoded);
        Assert.Contains(
            $"/Reports/Sales/Export?fromDate={from:yyyy-MM-dd}&toDate={today:yyyy-MM-dd}",
            decoded);
    }

    [Fact]
    public async Task Inventory_Page_Renders_Seeded_Stock_Snapshot_And_Reorder_List()
    {
        var (status, html) = await GetHtmlAsync("/Reports/Inventory");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        Assert.Contains("Inventory report", decoded);
        Assert.Contains("Active products", decoded);
        Assert.Contains("Where the money is tied up", decoded);
        Assert.Contains("Reorder list", decoded);

        Assert.Equal("8", StatValue(html, "Active products"));
        Assert.Contains("Bottled Water 500ml", decoded);
        Assert.Contains("Cola 1.5L", decoded);
        Assert.Contains("Beverages", decoded);
        Assert.Contains("Snacks", decoded);
        Assert.Contains("Household", decoded);
        Assert.Contains("Out", decoded);
        Assert.Contains("Export CSV", html);
        Assert.Contains("onclick=\"window.print()\"", html);
    }

    [Fact]
    public async Task Pipeline_Page_Renders_Seeded_Snapshot_And_Period_Leads_And_Activities()
    {
        var (status, html) = await GetHtmlAsync("/Reports/Pipeline");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        Assert.Contains("Pipeline report", decoded);
        Assert.Contains("Deals by stage", decoded);
        Assert.Contains("Leads", decoded);
        Assert.Contains("Where those leads stand now", decoded);
        Assert.Contains("Where they came from", decoded);
        Assert.Contains("Activities in the period", decoded);
        Assert.Contains("Follow-ups", decoded);

        Assert.Equal(Money(436000m), StatValue(html, "Open pipeline"));
        Assert.Equal(Money(92000m), StatValue(html, "Won"));
        Assert.Equal("50%", StatValue(html, "Win rate"));
        Assert.Equal("1", StatValue(html, "Open deals past their expected close"));
        Assert.Equal("4", StatValue(html, "Leads created"));
        Assert.Equal("0", StatValue(html, "Converted to customers"));
        Assert.Equal("0%", StatValue(html, "Conversion rate"));

        Assert.Contains("3 logged, 1 completed", decoded);
        Assert.Matches(new Regex(@"<td>Pending</td>\s*<td class=""text-end"">\s*2\s*</td>"), decoded);
        Assert.Matches(new Regex(@"<td>Overdue</td>\s*<td class=""text-end[^""]*"">\s*1\s*</td>"), decoded);
        Assert.Contains("Export all opportunities (CSV)", decoded);
    }

    [Fact]
    public async Task Customers_Page_Renders_Seeded_Top_Customer_And_New_Customer_Count()
    {
        var (status, html) = await GetHtmlAsync("/Reports/Customers");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        Assert.Contains("Customers report", decoded);
        Assert.Contains("Top customers", decoded);
        Assert.Contains("New customers added", decoded);

        Assert.Equal(Money(190m), StatValue(html, "From known customers"));
        Assert.Equal(Money(0m), StatValue(html, "Walk-in"));
        Assert.Equal("2", StatValue(html, "New customers added"));
        Assert.Contains("Maria Santos", decoded);
        Assert.Contains("href=\"/CRM/Customers/Details/", decoded);
        Assert.DoesNotContain("Juan Dela Cruz", decoded);
        Assert.Contains("Export CSV", html);
    }

    [Theory]
    [InlineData("/Reports")]
    [InlineData("/Reports/Sales")]
    [InlineData("/Reports/Inventory")]
    [InlineData("/Reports/Pipeline")]
    [InlineData("/Reports/Customers")]
    [InlineData("/Reports/Sales/Export")]
    [InlineData("/Reports/Inventory/Export")]
    [InlineData("/Reports/Pipeline/Export")]
    [InlineData("/Reports/Customers/Export")]
    public async Task Anonymous_Visitors_Are_Redirected_To_Login_From_Reports_And_Exports(
        string path)
    {
        var response = await AnonymousClient.GetAsync(path);

        AssertRedirectsToLogin(response);
    }

    [Theory]
    [InlineData(AppRoles.Cashier)]
    [InlineData(AppRoles.Sales)]
    [InlineData(AppRoles.CrmUser)]
    public async Task Non_Report_Roles_Are_Sent_To_Access_Denied(string role)
    {
        using var client = await SignInAsAsync(role, "reports-denied");

        AssertRedirectsToAccessDenied(await client.GetAsync("/Reports"));
        AssertRedirectsToAccessDenied(await client.GetAsync("/Reports/Sales"));
        AssertRedirectsToAccessDenied(await client.GetAsync("/Reports/Inventory/Export"));
    }

    [Theory]
    [InlineData(AppRoles.Administrator, true)]
    [InlineData(AppRoles.Manager, true)]
    [InlineData(AppRoles.Cashier, false)]
    [InlineData(AppRoles.Sales, false)]
    [InlineData(AppRoles.CrmUser, false)]
    public async Task Launcher_Hides_Reports_And_Profile_Shows_It_Only_With_Policy(
        string role,
        bool hasReports)
    {
        using var client = await SignInAsAsync(role, "reports-nav");

        var (status, html) = await GetHtmlAsync(client, "/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.DoesNotContain("Open Reports", html);
        Assert.DoesNotContain("href=\"/Reports\"", html);

        var (profileStatus, profileHtml) = await GetHtmlAsync(client, "/Account/Profile");

        Assert.Equal(HttpStatusCode.OK, profileStatus);
        Assert.Equal(hasReports, profileHtml.Contains("href=\"/Reports\""));
    }

    [Fact]
    public async Task Reports_Sidebar_Lists_Sections_And_Marks_The_Active_Link()
    {
        var (status, html) = await GetHtmlAsync("/Reports");

        Assert.Equal(HttpStatusCode.OK, status);
        var decoded = Decode(html);
        Assert.Contains("Reports", decoded);
        Assert.Contains("Overview", decoded);
        Assert.Contains("href=\"/Reports/Sales\"", html);
        Assert.Contains("href=\"/Reports/Inventory\"", html);
        Assert.Contains("href=\"/Reports/Pipeline\"", html);
        Assert.Contains("href=\"/Reports/Customers\"", html);
        Assert.Matches(
            new Regex(@"<a href=""/Reports""\s+class=""module-shell__nav-link is-active"">"),
            html);
        Assert.Matches(
            new Regex(@"<a href=""/Reports/Sales""\s+class=""module-shell__nav-link\s*"">"),
            html);

        var (salesStatus, salesHtml) = await GetHtmlAsync("/Reports/Sales");

        Assert.Equal(HttpStatusCode.OK, salesStatus);
        Assert.Matches(
            new Regex(@"<a href=""/Reports/Sales""\s+class=""module-shell__nav-link is-active"">"),
            salesHtml);
        Assert.Matches(
            new Regex(@"<a href=""/Reports""\s+class=""module-shell__nav-link\s*"">"),
            salesHtml);
    }

    [Theory]
    [InlineData("Sales")]
    [InlineData("Pipeline")]
    [InlineData("Customers")]
    public async Task DateRange_Defaults_To_The_Last_Thirty_Days(string report)
    {
        var today = BusinessTime.Today;

        var (status, html) = await GetHtmlAsync($"/Reports/{report}");

        Assert.Equal(HttpStatusCode.OK, status);
        var (from, to) = DateRangeInputs(html);
        Assert.Equal(today.AddDays(-29).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), from);
        Assert.Equal(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to);
    }

    [Fact]
    public async Task DateRange_Swaps_Reversed_Dates()
    {
        var today = BusinessTime.Today;
        var earlier = today.AddDays(-5);

        var (status, html) = await GetHtmlAsync(
            $"/Reports/Sales?fromDate={today:yyyy-MM-dd}&toDate={earlier:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.OK, status);
        var (from, to) = DateRangeInputs(html);
        Assert.Equal(earlier.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), from);
        Assert.Equal(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to);
    }

    [Theory]
    [InlineData("Sales")]
    [InlineData("Pipeline")]
    [InlineData("Customers")]
    public async Task DateRange_Caps_At_Three_Hundred_Sixty_Six_Days(string report)
    {
        var (status, html) = await GetHtmlAsync(
            $"/Reports/{report}?fromDate=2020-01-01&toDate=2021-12-31");

        Assert.Equal(HttpStatusCode.OK, status);
        var (from, to) = DateRangeInputs(html);
        Assert.Equal("2020-12-31", from);
        Assert.Equal("2021-12-31", to);
    }
}

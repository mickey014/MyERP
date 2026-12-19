using System.Globalization;
using OpenQA.Selenium;
using MyERP.SeleniumTests.Infrastructure;

namespace MyERP.SeleniumTests.Journeys;

/// <summary>
/// Reports read-only journey: opens the Reports module from the launcher,
/// visits every report page, checks the selected date range and export/print
/// controls, and never writes data. It shares the <c>E2E</c> collection and the
/// write gate with the real-data journeys.
/// </summary>
[Collection("E2E")]
public class ReportsJourneyTests : E2ETestBase
{
    public ReportsJourneyTests(E2EFixture fixture) : base(fixture)
    {
    }

    [E2EWriteFact]
    public void Reports_Journey_Shows_Every_Report_With_Range_And_Export_Controls()
    {
        Journey.Open("/Modules");
        Journey.WaitForText("Select a module to continue.");

        // The launcher card opens the Reports overview.
        var reportsCard = Wait(Driver).Until(d =>
            d.FindElements(By.CssSelector("a.module-card__btn[href='/Reports']"))
                .FirstOrDefault(link => link.Displayed));
        Assert.NotNull(reportsCard);
        Journey.Click(reportsCard!);
        Journey.WaitForPathEndsWith("/Reports");
        Journey.WaitForText("How the business is doing.");
        Journey.WaitForText("Sales");
        Journey.WaitForText("Inventory");
        Journey.WaitForText("Pipeline");
        Journey.WaitForText("Customers");

        // Every report appears in the module sidebar.
        var sidebarLinks = Driver.FindElements(By.CssSelector(".module-shell__nav-link"))
            .Select(link => link.GetAttribute("href") ?? string.Empty)
            .ToList();
        Assert.Contains(sidebarLinks, href => href.EndsWith("/Reports", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(sidebarLinks, href => href.EndsWith("/Reports/Sales", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(sidebarLinks, href => href.EndsWith("/Reports/Inventory", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(sidebarLinks, href => href.EndsWith("/Reports/Pipeline", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(sidebarLinks, href => href.EndsWith("/Reports/Customers", StringComparison.OrdinalIgnoreCase));

        // Sales defaults to the last 30 days and exposes CSV/print controls.
        var today = DateTime.Today;
        var defaultFrom = today.AddDays(-29);
        Journey.Open("/Reports/Sales");
        Journey.WaitForText("Sales report");
        Journey.WaitForText("How net sales add up");
        Journey.WaitForText("Sales by day");
        Journey.WaitForText("Top products by revenue");
        Assert.Equal(
            defaultFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Driver.FindElement(By.Id("fromDate")).GetAttribute("value"));
        Assert.Equal(
            today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Driver.FindElement(By.Id("toDate")).GetAttribute("value"));
        Assert.Contains(
            Driver.FindElements(By.CssSelector("a[href^='/Reports/Sales/Export']"))
                .ToList(),
            link => link.Displayed);
        Assert.Contains(
            Driver.FindElements(By.CssSelector("button[onclick='window.print()']"))
                .ToList(),
            button => button.Displayed);

        // A past range is reflected in the inputs, heading, and export link.
        Journey.Open("/Reports/Sales?fromDate=2025-06-01&toDate=2025-06-07");
        Journey.WaitForText("Jun 1, 2025");
        Assert.Equal("2025-06-01", Driver.FindElement(By.Id("fromDate")).GetAttribute("value"));
        Assert.Equal("2025-06-07", Driver.FindElement(By.Id("toDate")).GetAttribute("value"));
        var period = Driver.FindElement(By.CssSelector(".report-period")).Text;
        Assert.Contains("Jun 1, 2025", period);
        Assert.Contains("Jun 7, 2025", period);
        var salesExport = Driver.FindElement(By.CssSelector("a[href^='/Reports/Sales/Export']"))
            .GetAttribute("href");
        Assert.Contains("fromDate=2025-06-01", salesExport);
        Assert.Contains("toDate=2025-06-07", salesExport);

        // Inventory is a snapshot with its export and print controls.
        Journey.Open("/Reports/Inventory");
        Journey.WaitForText("Inventory report");
        Journey.WaitForText("Where the money is tied up");
        Journey.WaitForText("Reorder list");
        Assert.True(Driver.FindElements(By.CssSelector("a[href='/Reports/Inventory/Export']")).Count > 0);
        Assert.True(Driver.FindElements(By.CssSelector("button[onclick='window.print()']")).Count > 0);

        // Pipeline combines the current snapshot with period-filtered leads/activities.
        Journey.Open("/Reports/Pipeline");
        Journey.WaitForText("Pipeline report");
        Journey.WaitForText("Deals by stage");
        Journey.WaitForText("Where those leads stand now");
        Journey.WaitForText("Where they came from");
        Journey.WaitForText("Activities in the period");
        Journey.WaitForText("Follow-ups");
        Assert.True(Driver.FindElements(By.CssSelector("a[href='/Reports/Pipeline/Export']")).Count > 0);
        Assert.True(Driver.FindElements(By.Id("fromDate")).Count == 1);
        Assert.True(Driver.FindElements(By.Id("toDate")).Count == 1);

        // Customers shows the top-customer panel and period controls.
        Journey.Open("/Reports/Customers");
        Journey.WaitForText("Customers report");
        Journey.WaitForText("Top customers");
        Journey.WaitForText("New customers added");
        Assert.True(Driver.FindElements(By.CssSelector("a[href^='/Reports/Customers/Export']")).Count > 0);
        Assert.True(Driver.FindElements(By.CssSelector("button[onclick='window.print()']")).Count > 0);
        Assert.True(Driver.FindElements(By.Id("fromDate")).Count == 1);
        Assert.True(Driver.FindElements(By.Id("toDate")).Count == 1);
    }
}

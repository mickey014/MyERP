using System.Net;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Enums;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

/// <summary>Phase 10: policy-based route access and role-aware UI filtering.</summary>
public class AuthorizationTests : Phase10TestBase
{
    public AuthorizationTests(MyERPWebFactory factory) : base(factory)
    {
    }

    public static IEnumerable<object[]> RoleAccessCases()
    {
        // POS.Enter
        yield return [AppRoles.Administrator, "/POS", true];
        yield return [AppRoles.Manager, "/POS", true];
        yield return [AppRoles.Cashier, "/POS", true];
        yield return [AppRoles.Sales, "/POS", true];
        yield return [AppRoles.CrmUser, "/POS", false];

        yield return [AppRoles.Administrator, "/POS/Terminal", true];
        yield return [AppRoles.Manager, "/POS/Terminal", true];
        yield return [AppRoles.Cashier, "/POS/Terminal", true];
        yield return [AppRoles.Sales, "/POS/Terminal", true];
        yield return [AppRoles.CrmUser, "/POS/Terminal", false];

        yield return [AppRoles.Cashier, "/POS/Sales", true];
        yield return [AppRoles.Sales, "/POS/Sales", true];
        yield return [AppRoles.CrmUser, "/POS/Sales", false];

        // POS.Manage
        yield return [AppRoles.Administrator, "/POS/Products", true];
        yield return [AppRoles.Manager, "/POS/Products", true];
        yield return [AppRoles.Cashier, "/POS/Products", false];
        yield return [AppRoles.Sales, "/POS/Products", false];
        yield return [AppRoles.CrmUser, "/POS/Products", false];

        yield return [AppRoles.Manager, "/POS/Categories", true];
        yield return [AppRoles.Cashier, "/POS/Categories", false];

        yield return [AppRoles.Administrator, "/POS/Inventory", true];
        yield return [AppRoles.Manager, "/POS/Inventory", true];
        yield return [AppRoles.Cashier, "/POS/Inventory", false];
        yield return [AppRoles.Sales, "/POS/Inventory", false];

        yield return [AppRoles.Administrator, "/POS/Payments", true];
        yield return [AppRoles.Manager, "/POS/Payments", true];
        yield return [AppRoles.Sales, "/POS/Payments", false];

        yield return [AppRoles.Administrator, "/POS/Returns", true];
        yield return [AppRoles.Manager, "/POS/Returns", true];
        yield return [AppRoles.Cashier, "/POS/Returns", false];

        // CRM.Enter
        yield return [AppRoles.Administrator, "/CRM", true];
        yield return [AppRoles.Manager, "/CRM", true];
        yield return [AppRoles.Cashier, "/CRM", true];
        yield return [AppRoles.Sales, "/CRM", true];
        yield return [AppRoles.CrmUser, "/CRM", true];

        yield return [AppRoles.Administrator, "/CRM/Customers", true];
        yield return [AppRoles.Cashier, "/CRM/Customers", true];
        yield return [AppRoles.CrmUser, "/CRM/Customers", true];

        // CRM.Full
        yield return [AppRoles.Administrator, "/CRM/Leads", true];
        yield return [AppRoles.Manager, "/CRM/Leads", true];
        yield return [AppRoles.Sales, "/CRM/Leads", true];
        yield return [AppRoles.CrmUser, "/CRM/Leads", true];
        yield return [AppRoles.Cashier, "/CRM/Leads", false];

        yield return [AppRoles.Cashier, "/CRM/Opportunities", false];
        yield return [AppRoles.Cashier, "/CRM/Activities", false];
        yield return [AppRoles.Cashier, "/CRM/FollowUps", false];
        yield return [AppRoles.Sales, "/CRM/Opportunities", true];

        // Reports.Access
        yield return [AppRoles.Administrator, "/Reports", true];
        yield return [AppRoles.Manager, "/Reports", true];
        yield return [AppRoles.Cashier, "/Reports", false];
        yield return [AppRoles.Sales, "/Reports", false];
        yield return [AppRoles.CrmUser, "/Reports", false];

        yield return [AppRoles.Administrator, "/Reports/Sales", true];
        yield return [AppRoles.Manager, "/Reports/Sales", true];
        yield return [AppRoles.Cashier, "/Reports/Sales", false];
        yield return [AppRoles.Sales, "/Reports/Sales", false];
        yield return [AppRoles.CrmUser, "/Reports/Sales", false];

        yield return [AppRoles.Administrator, "/Reports/Inventory", true];
        yield return [AppRoles.Manager, "/Reports/Inventory", true];
        yield return [AppRoles.Cashier, "/Reports/Inventory", false];
        yield return [AppRoles.Sales, "/Reports/Inventory", false];
        yield return [AppRoles.CrmUser, "/Reports/Inventory", false];

        yield return [AppRoles.Administrator, "/Reports/Pipeline", true];
        yield return [AppRoles.Manager, "/Reports/Pipeline", true];
        yield return [AppRoles.Cashier, "/Reports/Pipeline", false];
        yield return [AppRoles.Sales, "/Reports/Pipeline", false];
        yield return [AppRoles.CrmUser, "/Reports/Pipeline", false];

        yield return [AppRoles.Administrator, "/Reports/Customers", true];
        yield return [AppRoles.Manager, "/Reports/Customers", true];
        yield return [AppRoles.Cashier, "/Reports/Customers", false];
        yield return [AppRoles.Sales, "/Reports/Customers", false];
        yield return [AppRoles.CrmUser, "/Reports/Customers", false];

        yield return [AppRoles.Administrator, "/Reports/Sales/Export", true];
        yield return [AppRoles.Manager, "/Reports/Sales/Export", true];
        yield return [AppRoles.Cashier, "/Reports/Sales/Export", false];
        yield return [AppRoles.Sales, "/Reports/Sales/Export", false];
        yield return [AppRoles.CrmUser, "/Reports/Sales/Export", false];

        yield return [AppRoles.Administrator, "/Reports/Inventory/Export", true];
        yield return [AppRoles.Manager, "/Reports/Inventory/Export", true];
        yield return [AppRoles.Cashier, "/Reports/Inventory/Export", false];
        yield return [AppRoles.Sales, "/Reports/Inventory/Export", false];
        yield return [AppRoles.CrmUser, "/Reports/Inventory/Export", false];

        yield return [AppRoles.Administrator, "/Reports/Pipeline/Export", true];
        yield return [AppRoles.Manager, "/Reports/Pipeline/Export", true];
        yield return [AppRoles.Cashier, "/Reports/Pipeline/Export", false];
        yield return [AppRoles.Sales, "/Reports/Pipeline/Export", false];
        yield return [AppRoles.CrmUser, "/Reports/Pipeline/Export", false];

        yield return [AppRoles.Administrator, "/Reports/Customers/Export", true];
        yield return [AppRoles.Manager, "/Reports/Customers/Export", true];
        yield return [AppRoles.Cashier, "/Reports/Customers/Export", false];
        yield return [AppRoles.Sales, "/Reports/Customers/Export", false];
        yield return [AppRoles.CrmUser, "/Reports/Customers/Export", false];

        // Admin.Only
        yield return [AppRoles.Administrator, "/Admin/Users", true];
        yield return [AppRoles.Administrator, "/Admin/Users/Create", true];
        yield return [AppRoles.Manager, "/Admin/Users", false];
        yield return [AppRoles.Cashier, "/Admin/Users", false];
        yield return [AppRoles.Sales, "/Admin/Users", false];
        yield return [AppRoles.CrmUser, "/Admin/Users", false];
    }

    [Theory]
    [MemberData(nameof(RoleAccessCases))]
    public async Task Roles_See_Only_The_Pages_Their_Policy_Allows(
        string role,
        string path,
        bool allowed)
    {
        using var client = await SignInAsAsync(role);

        var response = await client.GetAsync(path);

        if (allowed)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        else
        {
            AssertRedirectsToAccessDenied(response);
        }
    }

    [Fact]
    public async Task Cashier_Can_View_Sale_Details_Without_Void_Or_Return_Buttons()
    {
        var saleId = await DemoSaleIdAsync();
        using var client = await SignInAsAsync(AppRoles.Cashier);

        var (status, html) = await GetHtmlAsync(client, $"/POS/Sales/Details/{saleId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("INV-DEMO-0001", html);
        Assert.DoesNotContain("Void Sale", html);
        Assert.DoesNotContain("Process Return", html);
    }

    [Fact]
    public async Task Manager_Sees_Void_And_Return_Buttons_On_Sale_Details()
    {
        var saleId = await DemoSaleIdAsync();
        using var client = await SignInAsAsync(AppRoles.Manager);

        var (status, html) = await GetHtmlAsync(client, $"/POS/Sales/Details/{saleId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Void Sale", html);
        Assert.Contains("Process Return", html);
    }

    [Fact]
    public async Task Cashier_Cannot_Void_A_Sale()
    {
        var saleId = await DemoSaleIdAsync();
        using var client = await SignInAsAsync(AppRoles.Cashier);
        var token = await GetAntiforgeryTokenAsync(client, "/Account/ChangePassword");

        var response = await PostFormAsync(client, $"/POS/Sales/Void/{saleId}", token);

        AssertRedirectsToAccessDenied(response);

        Db.ChangeTracker.Clear();
        var sale = await Db.Sales.SingleAsync(s => s.SaleID == saleId);
        Assert.NotEqual(SaleStatus.Voided, sale.Status);
    }

    [Fact]
    public async Task Cashier_Sees_Sale_Links_But_Not_Pipeline_Tabs_On_A_Customer_Profile()
    {
        var (salId, customerId) = await DemoIdsAsync();
        using var client = await SignInAsAsync(AppRoles.Cashier);

        var (status, html) = await GetHtmlAsync(client, $"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("INV-DEMO-0001", html);
        Assert.Contains($"/POS/Sales/Details/{salId}", html);
        Assert.DoesNotContain("data-bs-target=\"#tab-activities\"", html);
        Assert.DoesNotContain("data-bs-target=\"#tab-leads\"", html);
        Assert.DoesNotContain("data-bs-target=\"#tab-opportunities\"", html);
        Assert.DoesNotContain("data-bs-target=\"#tab-followups\"", html);
    }

    [Fact]
    public async Task CRM_User_Sees_Pipeline_Tabs_But_No_Sale_Links_On_A_Customer_Profile()
    {
        var (saleId, customerId) = await DemoIdsAsync();
        using var client = await SignInAsAsync(AppRoles.CrmUser);

        var (status, html) = await GetHtmlAsync(client, $"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("INV-DEMO-0001", html);
        Assert.Contains("data-bs-target=\"#tab-activities\"", html);
        Assert.Contains("data-bs-target=\"#tab-leads\"", html);
        Assert.Contains("data-bs-target=\"#tab-opportunities\"", html);
        Assert.Contains("data-bs-target=\"#tab-followups\"", html);
        Assert.DoesNotContain($"/POS/Sales/Details/{saleId}", html);
    }

    [Fact]
    public async Task Sales_Role_Sees_Pipeline_Tabs_And_Sale_Links_On_A_Customer_Profile()
    {
        var (saleId, customerId) = await DemoIdsAsync();
        using var client = await SignInAsAsync(AppRoles.Sales);

        var (status, html) = await GetHtmlAsync(client, $"/CRM/Customers/Details/{customerId}");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("data-bs-target=\"#tab-activities\"", html);
        Assert.Contains($"/POS/Sales/Details/{saleId}", html);
    }

    [Theory]
    [InlineData(AppRoles.Administrator, true, true, true, true)]
    [InlineData(AppRoles.Manager, true, true, false, true)]
    [InlineData(AppRoles.Cashier, true, true, false, false)]
    [InlineData(AppRoles.Sales, true, true, false, false)]
    [InlineData(AppRoles.CrmUser, false, true, false, false)]
    public async Task Module_Launcher_And_Navbar_Show_Only_Allowed_Sections(
        string role,
        bool hasPos,
        bool hasCrm,
        bool hasAdmin,
        bool hasReports)
    {
        using var client = await SignInAsAsync(role);

        var (status, html) = await GetHtmlAsync(client, "/Modules");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(hasPos, html.Contains("Open POS"));
        Assert.Equal(hasCrm, html.Contains("Open CRM"));
        Assert.Equal(hasAdmin, html.Contains("Open Administration"));
        Assert.Equal(hasReports, html.Contains("Open Reports"));
        Assert.Equal(hasPos, html.Contains("href=\"/POS\""));
        Assert.Equal(hasCrm, html.Contains("href=\"/CRM\""));
        Assert.Equal(hasAdmin, html.Contains("href=\"/Admin/Users\""));
        Assert.Equal(hasReports, html.Contains("href=\"/Reports\""));
    }

    [Fact]
    public async Task Cashier_POS_Sidebar_Hides_Manage_Items()
    {
        using var client = await SignInAsAsync(AppRoles.Cashier);

        var (status, html) = await GetHtmlAsync(client, "/POS");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("href=\"/POS/Terminal\"", html);
        Assert.Contains("href=\"/POS/Sales\"", html);
        Assert.DoesNotContain("href=\"/POS/Products\"", html);
        Assert.DoesNotContain("href=\"/POS/Categories\"", html);
        Assert.DoesNotContain("href=\"/POS/Payments\"", html);
        Assert.DoesNotContain("href=\"/POS/Returns\"", html);
        Assert.DoesNotContain("href=\"/POS/Inventory\"", html);
    }

    [Fact]
    public async Task Manager_POS_Sidebar_Shows_All_Items()
    {
        using var client = await SignInAsAsync(AppRoles.Manager);

        var (status, html) = await GetHtmlAsync(client, "/POS");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("href=\"/POS/Terminal\"", html);
        Assert.Contains("href=\"/POS/Products\"", html);
        Assert.Contains("href=\"/POS/Categories\"", html);
        Assert.Contains("href=\"/POS/Payments\"", html);
        Assert.Contains("href=\"/POS/Returns\"", html);
        Assert.Contains("href=\"/POS/Inventory\"", html);
    }

    [Fact]
    public async Task Cashier_CRM_Sidebar_Hides_Pipeline_Items()
    {
        using var client = await SignInAsAsync(AppRoles.Cashier);

        var (status, html) = await GetHtmlAsync(client, "/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("href=\"/CRM/Customers\"", html);
        Assert.DoesNotContain("href=\"/CRM/Leads\"", html);
        Assert.DoesNotContain("href=\"/CRM/Opportunities\"", html);
        Assert.DoesNotContain("href=\"/CRM/Activities\"", html);
        Assert.DoesNotContain("href=\"/CRM/FollowUps\"", html);
    }

    [Fact]
    public async Task CRM_User_Sidebar_Shows_Pipeline_Items()
    {
        using var client = await SignInAsAsync(AppRoles.CrmUser);

        var (status, html) = await GetHtmlAsync(client, "/CRM");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("href=\"/CRM/Customers\"", html);
        Assert.Contains("href=\"/CRM/Leads\"", html);
        Assert.Contains("href=\"/CRM/Opportunities\"", html);
        Assert.Contains("href=\"/CRM/Activities\"", html);
        Assert.Contains("href=\"/CRM/FollowUps\"", html);
    }

    private async Task<long> DemoSaleIdAsync()
    {
        var (saleId, _) = await DemoIdsAsync();
        return saleId;
    }

    private async Task<(long SaleId, int CustomerId)> DemoIdsAsync()
    {
        Db.ChangeTracker.Clear();
        var saleId = await Db.Sales
            .Where(sale => sale.InvoiceNumber == "INV-DEMO-0001")
            .Select(sale => sale.SaleID)
            .SingleAsync();
        var customerId = await Db.Customers
            .Where(customer => customer.CustomerCode == "CUST-DEMO-001")
            .Select(customer => customer.CustomerID)
            .SingleAsync();
        return (saleId, customerId);
    }
}

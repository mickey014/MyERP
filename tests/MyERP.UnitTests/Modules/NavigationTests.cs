using MyERP.Domain.Security;
using MyERP.Infrastructure.Configurations;

namespace MyERP.UnitTests.Modules;

public class ModuleRegistryTests
{
    [Fact]
    public void GetModules_ReturnsPosCrmAndAdministrationEnabled()
    {
        var modules = ModuleRegistry.GetModules();

        var pos = Assert.Single(modules, m => m.Title == "POS System");
        Assert.True(pos.IsEnabled);
        Assert.Equal("/POS", pos.Url);
        Assert.Equal(PolicyNames.PosEnter, pos.RequiredPolicy);
        Assert.Contains("POS Terminal", pos.Features);

        var crm = Assert.Single(modules, m => m.Title == "CRM System");
        Assert.True(crm.IsEnabled);
        Assert.Equal("/CRM", crm.Url);
        Assert.Equal(PolicyNames.CrmEnter, crm.RequiredPolicy);
        Assert.Contains("Customers", crm.Features);

        var admin = Assert.Single(modules, m => m.Title == "Administration");
        Assert.True(admin.IsEnabled);
        Assert.Equal("/Admin/Users", admin.Url);
        Assert.Equal(PolicyNames.AdminOnly, admin.RequiredPolicy);
        Assert.Contains("Users", admin.Features);
    }

    [Fact]
    public void GetModules_ComingSoonModulesAreDisabled()
    {
        var modules = ModuleRegistry.GetModules();

        var comingSoon = modules
            .Where(m => m.Title != "POS System"
                && m.Title != "CRM System"
                && m.Title != "Administration")
            .ToList();
        Assert.NotEmpty(comingSoon);
        Assert.All(comingSoon, m =>
        {
            Assert.False(m.IsEnabled);
            Assert.Equal("Coming Soon", m.Badge);
        });
    }
}

public class NavigationTests
{
    [Fact]
    public void PosSidebar_HasEveryPosPage()
    {
        var sidebar = POSNavigation.GetSideBar();

        Assert.Equal("POS System", sidebar.ModuleTitle);
        Assert.Collection(sidebar.Items,
            i => { Assert.Equal("/POS", i.Url); Assert.Equal(PolicyNames.PosEnter, i.Policy); },
            i => { Assert.Equal("/POS/Terminal", i.Url); Assert.Equal(PolicyNames.PosEnter, i.Policy); },
            i => { Assert.Equal("/POS/Products", i.Url); Assert.Equal(PolicyNames.PosManage, i.Policy); },
            i => { Assert.Equal("/POS/Categories", i.Url); Assert.Equal(PolicyNames.PosManage, i.Policy); },
            i => { Assert.Equal("/POS/Sales", i.Url); Assert.Equal(PolicyNames.PosEnter, i.Policy); },
            i => { Assert.Equal("/POS/Payments", i.Url); Assert.Equal(PolicyNames.PosManage, i.Policy); },
            i => { Assert.Equal("/POS/Returns", i.Url); Assert.Equal(PolicyNames.PosManage, i.Policy); },
            i => { Assert.Equal("/POS/Inventory", i.Url); Assert.Equal(PolicyNames.PosManage, i.Policy); });
    }

    [Fact]
    public void CrmSidebar_HasEveryCrmPage()
    {
        var sidebar = CRMNavigation.GetSideBar();

        Assert.Equal("CRM System", sidebar.ModuleTitle);
        Assert.Collection(sidebar.Items,
            i => { Assert.Equal("/CRM", i.Url); Assert.Equal(PolicyNames.CrmEnter, i.Policy); },
            i => { Assert.Equal("/CRM/Customers", i.Url); Assert.Equal(PolicyNames.CrmEnter, i.Policy); },
            i => { Assert.Equal("/CRM/Leads", i.Url); Assert.Equal(PolicyNames.CrmFull, i.Policy); },
            i => { Assert.Equal("/CRM/Opportunities", i.Url); Assert.Equal(PolicyNames.CrmFull, i.Policy); },
            i => { Assert.Equal("/CRM/Activities", i.Url); Assert.Equal(PolicyNames.CrmFull, i.Policy); },
            i => { Assert.Equal("/CRM/FollowUps", i.Url); Assert.Equal(PolicyNames.CrmFull, i.Policy); });
    }
}

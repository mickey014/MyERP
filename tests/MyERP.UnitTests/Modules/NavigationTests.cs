using MyERP.Infrastructure.Configurations;

namespace MyERP.UnitTests.Modules;

public class ModuleRegistryTests
{
    [Fact]
    public void GetModules_ReturnsPosAndCrmEnabled()
    {
        var modules = ModuleRegistry.GetModules();

        var pos = Assert.Single(modules, m => m.Title == "POS System");
        Assert.True(pos.IsEnabled);
        Assert.Equal("/POS", pos.Url);
        Assert.Contains("POS Terminal", pos.Features);

        var crm = Assert.Single(modules, m => m.Title == "CRM System");
        Assert.True(crm.IsEnabled);
        Assert.Equal("/CRM", crm.Url);
        Assert.Contains("Customers", crm.Features);
    }

    [Fact]
    public void GetModules_ComingSoonModulesAreDisabled()
    {
        var modules = ModuleRegistry.GetModules();

        var comingSoon = modules.Where(m => m.Title != "POS System" && m.Title != "CRM System").ToList();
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
            i => Assert.Equal("/POS", i.Url),
            i => Assert.Equal("/POS/Terminal", i.Url),
            i => Assert.Equal("/POS/Products", i.Url),
            i => Assert.Equal("/POS/Categories", i.Url),
            i => Assert.Equal("/POS/Sales", i.Url),
            i => Assert.Equal("/POS/Payments", i.Url),
            i => Assert.Equal("/POS/Returns", i.Url),
            i => Assert.Equal("/POS/Inventory", i.Url));
    }

    [Fact]
    public void CrmSidebar_HasEveryCrmPage()
    {
        var sidebar = CRMNavigation.GetSideBar();

        Assert.Equal("CRM System", sidebar.ModuleTitle);
        Assert.Collection(sidebar.Items,
            i => Assert.Equal("/CRM", i.Url),
            i => Assert.Equal("/CRM/Customers", i.Url),
            i => Assert.Equal("/CRM/Leads", i.Url),
            i => Assert.Equal("/CRM/Opportunities", i.Url),
            i => Assert.Equal("/CRM/Activities", i.Url),
            i => Assert.Equal("/CRM/FollowUps", i.Url));
    }
}

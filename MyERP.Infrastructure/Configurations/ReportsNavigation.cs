using MyERP.Application.Modules;
using MyERP.Domain.Security;

namespace MyERP.Infrastructure.Configurations
{
    public static class ReportsNavigation
    {
        public static ModuleSidebarDto GetSideBar()
        {
            return new ModuleSidebarDto
            {
                ModuleTitle = "Reports",
                ModuleIcon = "fa-solid fa-chart-line",
                Items =
                [
                    new() { Label = "Overview", Icon = "fa-solid fa-gauge-high", Url = "/Reports", Policy = PolicyNames.ReportsAccess },
                    new() { Label = "Sales", Icon = "fa-solid fa-receipt", Url = "/Reports/Sales", Policy = PolicyNames.ReportsAccess },
                    new() { Label = "Inventory", Icon = "fa-solid fa-warehouse", Url = "/Reports/Inventory", Policy = PolicyNames.ReportsAccess },
                    new() { Label = "Pipeline", Icon = "fa-solid fa-filter-circle-dollar", Url = "/Reports/Pipeline", Policy = PolicyNames.ReportsAccess },
                    new() { Label = "Customers", Icon = "fa-solid fa-address-book", Url = "/Reports/Customers", Policy = PolicyNames.ReportsAccess }
                ]
            };
        }
    }
}

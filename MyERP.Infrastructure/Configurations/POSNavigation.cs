using MyERP.Application.Modules;
using MyERP.Domain.Security;

namespace MyERP.Infrastructure.Configurations
{
    public static class POSNavigation
    {
        public static ModuleSidebarDto GetSideBar()
        {
            return new ModuleSidebarDto
            {
                ModuleTitle = "POS System",
                ModuleIcon = "fa-solid fa-cash-register",
                Items =
                [
                    new() { Label = "Dashboard", Icon = "fa-solid fa-gauge-high", Url = "/POS", Policy = PolicyNames.PosEnter },
                    new() { Label = "Terminal", Icon = "fa-solid fa-cash-register", Url = "/POS/Terminal", Policy = PolicyNames.PosEnter },
                    new() { Label = "Products", Icon = "fa-solid fa-box", Url = "/POS/Products", Policy = PolicyNames.PosManage },
                    new() { Label = "Categories", Icon = "fa-solid fa-tags", Url = "/POS/Categories", Policy = PolicyNames.PosManage },
                    new() { Label = "Sales", Icon = "fa-solid fa-receipt", Url = "/POS/Sales", Policy = PolicyNames.PosEnter },
                    new() { Label = "Payments", Icon = "fa-solid fa-credit-card", Url = "/POS/Payments", Policy = PolicyNames.PosManage },
                    new() { Label = "Returns", Icon = "fa-solid fa-rotate-left", Url = "/POS/Returns", Policy = PolicyNames.PosManage },
                    new() { Label = "Inventory", Icon = "fa-solid fa-warehouse", Url = "/POS/Inventory", Policy = PolicyNames.PosManage }
                ]
            };
        }
    }
}

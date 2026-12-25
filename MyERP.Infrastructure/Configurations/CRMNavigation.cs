using MyERP.Application.Modules;
using MyERP.Domain.Security;

namespace MyERP.Infrastructure.Configurations
{
    public static class CRMNavigation
    {
        public static ModuleSidebarDto GetSideBar()
        {
            return new ModuleSidebarDto
            {
                ModuleTitle = "CRM System",
                ModuleIcon = "fa-solid fa-users",
                Items =
                [
                    new() { Label = "Dashboard", Icon = "fa-solid fa-gauge-high", Url = "/CRM", Policy = PolicyNames.CrmEnter },
                    new() { Label = "Customers", Icon = "fa-solid fa-address-book", Url = "/CRM/Customers", Policy = PolicyNames.CrmEnter },
                    new() { Label = "Leads", Icon = "fa-solid fa-user-plus", Url = "/CRM/Leads", Policy = PolicyNames.CrmFull },
                    new() { Label = "Opportunities", Icon = "fa-solid fa-handshake", Url = "/CRM/Opportunities", Policy = PolicyNames.CrmFull },
                    new() { Label = "Activities", Icon = "fa-solid fa-calendar-check", Url = "/CRM/Activities", Policy = PolicyNames.CrmFull },
                    new() { Label = "Follow-ups", Icon = "fa-solid fa-bell", Url = "/CRM/FollowUps", Policy = PolicyNames.CrmFull }
                ]
            };
        }
    }
}

using MyERP.Application.ReadModels.Dashboard;
using MyERP.Web.Modules.Module.ViewModels;

namespace MyERP.Web.Modules.CRM.ViewModels.Dashboard
{
    public static class CrmDashboardViewModelMappings
    {
        public static ModuleDashboardPageViewModel ToViewModel(
            this CrmDashboardReadModel dashboard) => new()
        {
            PageTitle = "CRM Dashboard",
            PageSubtitle = "Where customer relationships stand today.",
            Stats = new List<DashboardStatViewModel>
            {
                new()
                {
                    Label = "Total Customers",
                    Value = dashboard.TotalCustomers.ToString("N0"),
                    Icon = "fa-solid fa-address-book"
                },
                new()
                {
                    Label = "New Customers (30d)",
                    Value = dashboard.NewCustomersLast30Days.ToString("N0"),
                    Icon = "fa-solid fa-user-plus"
                },
                new()
                {
                    Label = "Open Leads",
                    Value = dashboard.OpenLeads.ToString("N0"),
                    Icon = "fa-solid fa-bullseye"
                },
                new()
                {
                    Label = "Open Opportunities",
                    Value = dashboard.OpenOpportunities.ToString("N0"),
                    Icon = "fa-solid fa-handshake"
                },
                new()
                {
                    Label = "Pending Follow-ups",
                    Value = dashboard.PendingFollowUps.ToString("N0"),
                    Icon = "fa-solid fa-bell"
                }
            }
        };
    }
}

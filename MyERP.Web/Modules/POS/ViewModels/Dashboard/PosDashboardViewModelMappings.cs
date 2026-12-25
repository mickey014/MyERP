using MyERP.Application.ReadModels.Dashboard;
using MyERP.Web.Modules.Module.ViewModels;

namespace MyERP.Web.Modules.POS.ViewModels.Dashboard
{
    public static class PosDashboardViewModelMappings
    {
        public static ModuleDashboardPageViewModel ToViewModel(
            this PosDashboardReadModel dashboard) => new()
        {
            PageTitle = "POS Dashboard",
            PageSubtitle = "Today's activity across the register.",
            Stats = new List<DashboardStatViewModel>
            {
                new()
                {
                    Label = "Today's Sales",
                    Value = $"\u20b1{dashboard.TodaySalesTotal:N2}",
                    Icon = "fa-solid fa-sack-dollar"
                },
                new()
                {
                    Label = "Today's Transactions",
                    Value = dashboard.TodayTransactionCount.ToString("N0"),
                    Icon = "fa-solid fa-receipt"
                },
                new()
                {
                    Label = "Total Products",
                    Value = dashboard.ActiveProductCount.ToString("N0"),
                    Icon = "fa-solid fa-box"
                },
                new()
                {
                    Label = "Low Stock",
                    Value = dashboard.LowStockCount.ToString("N0"),
                    Icon = "fa-solid fa-triangle-exclamation"
                }
            }
        };
    }
}

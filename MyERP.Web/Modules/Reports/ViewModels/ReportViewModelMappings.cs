using MyERP.Application.ReadModels.Reports;

namespace MyERP.Web.Modules.Reports.ViewModels;

public static class ReportViewModelMappings
{
    public static SalesReportViewModel ToViewModel(this SalesReportReadModel report)
    {
        var daily = report.Daily
            .Select(day => new DailySalesRowViewModel
            {
                Date = day.Date,
                Count = day.Count,
                Total = day.Total
            })
            .ToList();

        var maxDay = daily.Count == 0 ? 0m : daily.Max(day => day.Total);
        foreach (var day in daily)
        {
            day.Percent = maxDay > 0 ? day.Total / maxDay * 100 : 0m;
        }

        return new SalesReportViewModel
        {
            From = report.From,
            To = report.To,
            ReportAction = "Sales",
            TransactionCount = report.TransactionCount,
            GrossSales = report.GrossSales,
            Discounts = report.Discounts,
            Tax = report.Tax,
            NetSales = report.NetSales,
            AverageSale = report.AverageSale,
            VoidedCount = report.VoidedCount,
            VoidedAmount = report.VoidedAmount,
            Refunds = report.Refunds,
            Daily = daily,
            PaymentMethods = MapMoneyBars(report.PaymentMethods),
            TopProducts = MapMoneyBars(
                report.TopProducts,
                row => $"{row.Quantity ?? 0m:N0} sold"),
            Cashiers = MapMoneyBars(
                report.Cashiers,
                row => row.Count == 1 ? "1 sale" : $"{row.Count ?? 0:N0} sales")
        };
    }

    public static InventoryReportViewModel ToViewModel(this InventoryReportReadModel report)
    {
        var categories = report.Categories
            .Select(category => new CategoryStockRowViewModel
            {
                Category = category.Category,
                Products = category.Products,
                Units = category.Units,
                CostValue = category.CostValue,
                RetailValue = category.RetailValue
            })
            .ToList();

        var maxCost = categories.Count == 0 ? 0m : categories.Max(category => category.CostValue);
        foreach (var category in categories)
        {
            category.Percent = maxCost > 0 ? category.CostValue / maxCost * 100 : 0m;
        }

        return new InventoryReportViewModel
        {
            ProductCount = report.ProductCount,
            UnitsOnHand = report.UnitsOnHand,
            CostValue = report.CostValue,
            RetailValue = report.RetailValue,
            OutOfStockCount = report.OutOfStockCount,
            LowStockCount = report.LowStockCount,
            Categories = categories,
            LowStock = report.LowStock
                .Select(item => new LowStockRowViewModel
                {
                    ProductID = item.ProductID,
                    SKU = item.SKU,
                    Name = item.Name,
                    Category = item.Category,
                    OnHand = item.OnHand,
                    ReorderLevel = item.ReorderLevel
                })
                .ToList()
        };
    }

    public static PipelineReportViewModel ToViewModel(this PipelineReportReadModel report)
    {
        return new PipelineReportViewModel
        {
            From = report.From,
            To = report.To,
            ReportAction = "Pipeline",
            OpenOpportunities = report.OpenOpportunities,
            OpenValue = report.OpenValue,
            WonCount = report.WonCount,
            WonValue = report.WonValue,
            LostCount = report.LostCount,
            LostValue = report.LostValue,
            OverdueOpportunities = report.OverdueOpportunities,
            WinRate = report.WinRate,
            Stages = MapMoneyBars(
                report.Stages,
                row => row.Count == 1 ? "1 deal" : $"{row.Count ?? 0:N0} deals"),
            LeadsCreated = report.LeadsCreated,
            LeadsConverted = report.LeadsConverted,
            ConversionRate = report.ConversionRate,
            LeadsByStatus = MapCountBars(report.LeadsByStatus),
            LeadsBySource = MapCountBars(report.LeadsBySource),
            ActivitiesLogged = report.ActivitiesLogged,
            ActivitiesCompleted = report.ActivitiesCompleted,
            ActivitiesByType = MapCountBars(report.ActivitiesByType),
            PendingFollowUps = report.PendingFollowUps,
            OverdueFollowUps = report.OverdueFollowUps
        };
    }

    public static CustomersReportViewModel ToViewModel(this CustomersReportReadModel report)
    {
        var customers = report.TopCustomers
            .Select(customer => new TopCustomerRowViewModel
            {
                CustomerID = customer.CustomerID,
                Name = customer.Name,
                Orders = customer.Orders,
                Total = customer.Total,
                LastPurchase = customer.LastPurchase
            })
            .ToList();

        var maxTotal = customers.Count == 0 ? 0m : customers.Max(customer => customer.Total);
        foreach (var customer in customers)
        {
            customer.Percent = maxTotal > 0 ? customer.Total / maxTotal * 100 : 0m;
        }

        return new CustomersReportViewModel
        {
            From = report.From,
            To = report.To,
            ReportAction = "Customers",
            IdentifiedSalesCount = report.IdentifiedSalesCount,
            IdentifiedSalesAmount = report.IdentifiedSalesAmount,
            WalkInSalesCount = report.WalkInSalesCount,
            WalkInSalesAmount = report.WalkInSalesAmount,
            NewCustomers = report.NewCustomers,
            TopCustomers = customers
        };
    }

    private static List<BarRowViewModel> MapMoneyBars(
        IEnumerable<ReportBarRow> rows,
        Func<ReportBarRow, string?>? detail = null)
    {
        var list = rows
            .Select(row => new BarRowViewModel
            {
                Label = row.Label,
                Amount = row.Amount,
                Quantity = row.Quantity,
                Count = row.Count,
                ValueText = Money(row.Amount),
                Detail = detail?.Invoke(row)
            })
            .ToList();

        ScaleBars(list);
        return list;
    }

    private static List<BarRowViewModel> MapCountBars(IEnumerable<ReportBarRow> rows)
    {
        var list = rows
            .Select(row => new BarRowViewModel
            {
                Label = row.Label,
                Amount = row.Amount,
                Quantity = row.Quantity,
                Count = row.Count,
                ValueText = (row.Count ?? 0).ToString("N0")
            })
            .ToList();

        ScaleBars(list);
        return list;
    }

    private static string Money(decimal amount) => "\u20b1" + amount.ToString("N2");

    /// <summary>Sets each row's bar width relative to the largest Amount in the list.</summary>
    private static void ScaleBars(List<BarRowViewModel> rows)
    {
        var max = rows.Count == 0 ? 0m : rows.Max(row => row.Amount);
        foreach (var row in rows)
        {
            row.Percent = max > 0 ? row.Amount / max * 100 : 0m;
        }
    }
}

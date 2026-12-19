using System.Globalization;
using MyERP.Application.ReadModels.Reports;
using MyERP.Web.Modules.Reports.ViewModels;

namespace MyERP.UnitTests.Modules;

public class ReportViewModelMappingsTests
{
    private static string Money(decimal amount) => "\u20b1" + amount.ToString("N2");

    [Fact]
    public void Sales_MapsTotalsBarsDetailsAndPercentages()
    {
        var report = new SalesReportReadModel
        {
            From = new DateTime(2026, 1, 1),
            To = new DateTime(2026, 1, 2),
            TransactionCount = 3,
            GrossSales = 310m,
            Discounts = 10m,
            Tax = 5m,
            NetSales = 305m,
            AverageSale = 101.67m,
            VoidedCount = 1,
            VoidedAmount = 50m,
            Refunds = 20m,
            Daily =
            {
                new DailySalesRowReadModel { Date = new DateTime(2026, 1, 1), Count = 2, Total = 200m },
                new DailySalesRowReadModel { Date = new DateTime(2026, 1, 2), Count = 1, Total = 100m }
            },
            PaymentMethods =
            {
                new ReportBarRow { Label = "Cash", Amount = 200m },
                new ReportBarRow { Label = "GCash", Amount = 105m }
            },
            TopProducts =
            {
                new ReportBarRow { Label = "Cola 1.5L", Amount = 130m, Quantity = 3m }
            },
            Cashiers =
            {
                new ReportBarRow { Label = "Ana", Amount = 200m, Count = 1 },
                new ReportBarRow { Label = "Ben", Amount = 105m, Count = 2 }
            }
        };

        var vm = report.ToViewModel();

        Assert.Equal("Sales", vm.ReportAction);
        Assert.Equal(285m, vm.NetAfterRefunds);
        Assert.Equal(100m, vm.Daily[0].Percent);
        Assert.Equal(50m, vm.Daily[1].Percent);
        Assert.Equal("50.0", vm.Daily[1].PercentCss);

        Assert.Equal(Money(200m), vm.PaymentMethods[0].ValueText);
        Assert.Equal(100m, vm.PaymentMethods[0].Percent);
        Assert.Equal(52.5m, vm.PaymentMethods[1].Percent);

        Assert.Equal("3 sold", vm.TopProducts[0].Detail);
        Assert.Equal(Money(130m), vm.TopProducts[0].ValueText);

        Assert.Equal("1 sale", vm.Cashiers[0].Detail);
        Assert.Equal("2 sales", vm.Cashiers[1].Detail);
    }

    [Fact]
    public void Inventory_MapsCategoriesLowStockAndShortfalls()
    {
        var report = new InventoryReportReadModel
        {
            ProductCount = 4,
            UnitsOnHand = 15m,
            CostValue = 140m,
            RetailValue = 220m,
            OutOfStockCount = 1,
            LowStockCount = 1,
            Categories =
            {
                new CategoryStockRowReadModel
                {
                    Category = "Beverages", Products = 2, Units = 15m, CostValue = 140m, RetailValue = 220m
                },
                new CategoryStockRowReadModel
                {
                    Category = "Snacks", Products = 2, Units = 0m, CostValue = 0m, RetailValue = 0m
                }
            },
            LowStock =
            {
                new LowStockRowReadModel
                {
                    ProductID = 1, SKU = "BEV-001", Name = "Water", Category = "Beverages", OnHand = 5, ReorderLevel = 24
                },
                new LowStockRowReadModel
                {
                    ProductID = 2, SKU = "SNK-001", Name = "Chips", Category = "Snacks", OnHand = 0, ReorderLevel = 30
                }
            }
        };

        var vm = report.ToViewModel();

        Assert.Equal(80m, vm.PotentialMargin);
        Assert.Equal(100m, vm.Categories[0].Percent);
        Assert.Equal(0m, vm.Categories[1].Percent);
        Assert.Equal(19, vm.LowStock[0].Shortfall);
        Assert.False(vm.LowStock[0].IsOut);
        Assert.Equal(30, vm.LowStock[1].Shortfall);
        Assert.True(vm.LowStock[1].IsOut);
    }

    [Fact]
    public void Pipeline_MapsSnapshotLeadAndActivityLists()
    {
        var report = new PipelineReportReadModel
        {
            From = new DateTime(2026, 1, 1),
            To = new DateTime(2026, 1, 31),
            OpenOpportunities = 4,
            OpenValue = 436000m,
            WonCount = 1,
            WonValue = 92000m,
            LostCount = 1,
            LostValue = 60000m,
            OverdueOpportunities = 1,
            WinRate = 50m,
            Stages =
            {
                new ReportBarRow { Label = "Won", Amount = 92000m, Count = 1 },
                new ReportBarRow { Label = "New", Amount = 46000m, Count = 2 }
            },
            LeadsCreated = 4,
            LeadsConverted = 1,
            ConversionRate = 25m,
            LeadsByStatus =
            {
                new ReportBarRow { Label = "New", Amount = 3m, Count = 3 },
                new ReportBarRow { Label = "Converted", Amount = 1m, Count = 1 }
            },
            LeadsBySource =
            {
                new ReportBarRow { Label = "Website", Amount = 4m, Count = 4 }
            },
            ActivitiesLogged = 3,
            ActivitiesCompleted = 1,
            ActivitiesByType =
            {
                new ReportBarRow { Label = "Call", Amount = 2m, Count = 2 },
                new ReportBarRow { Label = "Email", Amount = 1m, Count = 1 }
            },
            PendingFollowUps = 2,
            OverdueFollowUps = 1
        };

        var vm = report.ToViewModel();

        Assert.Equal("Pipeline", vm.ReportAction);
        Assert.Equal(Money(92000m), vm.Stages[0].ValueText);
        Assert.Equal("1 deal", vm.Stages[0].Detail);
        Assert.Equal(100m, vm.Stages[0].Percent);
        Assert.Equal("2 deals", vm.Stages[1].Detail);
        Assert.Equal(50m, vm.Stages[1].Percent);
        Assert.Equal("3", vm.LeadsByStatus[0].ValueText);
        Assert.Equal(100m, vm.LeadsByStatus[0].Percent);
        Assert.Equal("4", vm.LeadsBySource[0].ValueText);
        Assert.Equal("2", vm.ActivitiesByType[0].ValueText);
        Assert.Equal(50m, vm.ActivitiesByType[1].Percent);
        Assert.Equal(2, vm.PendingFollowUps);
        Assert.Equal(1, vm.OverdueFollowUps);
    }

    [Fact]
    public void Customers_MapsTotalsAndTopCustomerPercentages()
    {
        var report = new CustomersReportReadModel
        {
            From = new DateTime(2026, 1, 1),
            To = new DateTime(2026, 1, 31),
            IdentifiedSalesCount = 2,
            IdentifiedSalesAmount = 300m,
            WalkInSalesCount = 1,
            WalkInSalesAmount = 50m,
            NewCustomers = 1,
            TopCustomers =
            {
                new TopCustomerRowReadModel
                {
                    CustomerID = 1,
                    Name = "Maria Santos",
                    Orders = 2,
                    Total = 200m,
                    LastPurchase = new DateTime(2026, 1, 20)
                },
                new TopCustomerRowReadModel
                {
                    CustomerID = 2,
                    Name = "Juan Dela Cruz",
                    Orders = 1,
                    Total = 100m,
                    LastPurchase = new DateTime(2026, 1, 10)
                }
            }
        };

        var vm = report.ToViewModel();

        Assert.Equal("Customers", vm.ReportAction);
        Assert.Equal(2, vm.IdentifiedSalesCount);
        Assert.Equal(300m, vm.IdentifiedSalesAmount);
        Assert.Equal(1, vm.WalkInSalesCount);
        Assert.Equal(50m, vm.WalkInSalesAmount);
        Assert.Equal(1, vm.NewCustomers);
        Assert.Equal(100m, vm.TopCustomers[0].Percent);
        Assert.Equal(50m, vm.TopCustomers[1].Percent);
        Assert.Equal("50.0", vm.TopCustomers[1].PercentCss);
    }

    [Fact]
    public void PercentCss_UsesInvariantDecimalSeparator()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var row = new BarRowViewModel { Percent = 12.5m };

            Assert.Equal("12.5", row.PercentCss);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }
}

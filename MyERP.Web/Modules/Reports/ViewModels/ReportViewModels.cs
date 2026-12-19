using System.Globalization;

namespace MyERP.Web.Modules.Reports.ViewModels;

/// <summary>Base for any report with a date range (inclusive, local calendar days).</summary>
public class ReportRangeViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }

    /// <summary>Which report action the shared date-range form submits to ("Sales", "Pipeline"...).</summary>
    public string ReportAction { get; set; } = string.Empty;
}

/// <summary>One labelled row with a horizontal bar — the app's chart, drawn with plain CSS.</summary>
public class BarRowViewModel
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? Quantity { get; set; }
    public int? Count { get; set; }

    /// <summary>The headline figure as it should read ("&#8369;1,200.00" or "14").</summary>
    public string ValueText { get; set; } = string.Empty;

    /// <summary>Optional smaller text under the label ("12 sold", "3 deals").</summary>
    public string? Detail { get; set; }

    /// <summary>0-100, relative to the largest row in the same list.</summary>
    public decimal Percent { get; set; }

    /// <summary>Invariant-culture text so a comma-decimal locale can't produce "width: 12,5%".</summary>
    public string PercentCss => Percent.ToString("0.0", CultureInfo.InvariantCulture);
}

// ---- Sales ----------------------------------------------------------------

public class SalesReportViewModel : ReportRangeViewModel
{
    public int TransactionCount { get; set; }
    public decimal GrossSales { get; set; }
    public decimal Discounts { get; set; }
    public decimal Tax { get; set; }
    public decimal NetSales { get; set; }
    public decimal AverageSale { get; set; }
    public int VoidedCount { get; set; }
    public decimal VoidedAmount { get; set; }
    public decimal Refunds { get; set; }
    public decimal NetAfterRefunds => NetSales - Refunds;

    public List<DailySalesRowViewModel> Daily { get; set; } = new();
    public List<BarRowViewModel> PaymentMethods { get; set; } = new();
    public List<BarRowViewModel> TopProducts { get; set; } = new();
    public List<BarRowViewModel> Cashiers { get; set; } = new();
}

public class DailySalesRowViewModel
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
    public decimal Total { get; set; }
    public decimal Percent { get; set; }
    public string PercentCss => Percent.ToString("0.0", CultureInfo.InvariantCulture);
}

// ---- Inventory --------------------------------------------------------------

public class InventoryReportViewModel
{
    public int ProductCount { get; set; }
    public decimal UnitsOnHand { get; set; }
    public decimal CostValue { get; set; }
    public decimal RetailValue { get; set; }
    public decimal PotentialMargin => RetailValue - CostValue;
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }

    public List<CategoryStockRowViewModel> Categories { get; set; } = new();
    public List<LowStockRowViewModel> LowStock { get; set; } = new();
}

public class CategoryStockRowViewModel
{
    public string Category { get; set; } = string.Empty;
    public int Products { get; set; }
    public decimal Units { get; set; }
    public decimal CostValue { get; set; }
    public decimal RetailValue { get; set; }
    public decimal Percent { get; set; }
    public string PercentCss => Percent.ToString("0.0", CultureInfo.InvariantCulture);
}

public class LowStockRowViewModel
{
    public int ProductID { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int OnHand { get; set; }
    public int ReorderLevel { get; set; }
    public int Shortfall => Math.Max(0, ReorderLevel - OnHand);
    public bool IsOut => OnHand <= 0;
}

// ---- Pipeline ---------------------------------------------------------------

public class PipelineReportViewModel : ReportRangeViewModel
{
    public int OpenOpportunities { get; set; }
    public decimal OpenValue { get; set; }
    public int WonCount { get; set; }
    public decimal WonValue { get; set; }
    public int LostCount { get; set; }
    public decimal LostValue { get; set; }
    public int OverdueOpportunities { get; set; }
    public decimal? WinRate { get; set; }

    public List<BarRowViewModel> Stages { get; set; } = new();

    public int LeadsCreated { get; set; }
    public int LeadsConverted { get; set; }
    public decimal? ConversionRate { get; set; }
    public List<BarRowViewModel> LeadsByStatus { get; set; } = new();
    public List<BarRowViewModel> LeadsBySource { get; set; } = new();

    public int ActivitiesLogged { get; set; }
    public int ActivitiesCompleted { get; set; }
    public List<BarRowViewModel> ActivitiesByType { get; set; } = new();

    public int PendingFollowUps { get; set; }
    public int OverdueFollowUps { get; set; }
}

// ---- Customers --------------------------------------------------------------

public class CustomersReportViewModel : ReportRangeViewModel
{
    public int IdentifiedSalesCount { get; set; }
    public decimal IdentifiedSalesAmount { get; set; }
    public int WalkInSalesCount { get; set; }
    public decimal WalkInSalesAmount { get; set; }
    public int NewCustomers { get; set; }

    public List<TopCustomerRowViewModel> TopCustomers { get; set; } = new();
}

public class TopCustomerRowViewModel
{
    public int CustomerID { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Orders { get; set; }
    public decimal Total { get; set; }
    public DateTime LastPurchase { get; set; }
    public decimal Percent { get; set; }
    public string PercentCss => Percent.ToString("0.0", CultureInfo.InvariantCulture);
}

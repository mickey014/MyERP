namespace MyERP.Application.ReadModels.Reports;

public sealed class ReportBarRow
{
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? Quantity { get; set; }
    public int? Count { get; set; }
}

// ---- Sales ----------------------------------------------------------------

public sealed class DailySalesRowReadModel
{
    public DateTime Date { get; set; }
    public int Count { get; set; }
    public decimal Total { get; set; }
}

public sealed class SalesReportReadModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }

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

    public List<DailySalesRowReadModel> Daily { get; set; } = new();
    public List<ReportBarRow> PaymentMethods { get; set; } = new();
    public List<ReportBarRow> TopProducts { get; set; } = new();
    public List<ReportBarRow> Cashiers { get; set; } = new();
}

// ---- Inventory --------------------------------------------------------------

public sealed class CategoryStockRowReadModel
{
    public string Category { get; set; } = string.Empty;
    public int Products { get; set; }
    public decimal Units { get; set; }
    public decimal CostValue { get; set; }
    public decimal RetailValue { get; set; }
}

public sealed class LowStockRowReadModel
{
    public int ProductID { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int OnHand { get; set; }
    public int ReorderLevel { get; set; }
}

public sealed class InventoryReportReadModel
{
    public int ProductCount { get; set; }
    public decimal UnitsOnHand { get; set; }
    public decimal CostValue { get; set; }
    public decimal RetailValue { get; set; }
    public decimal PotentialMargin => RetailValue - CostValue;
    public int OutOfStockCount { get; set; }
    public int LowStockCount { get; set; }

    public List<CategoryStockRowReadModel> Categories { get; set; } = new();
    public List<LowStockRowReadModel> LowStock { get; set; } = new();
}

public sealed class StockExportRowReadModel
{
    public int ProductID { get; set; }
    public string SKU { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int OnHand { get; set; }
    public int ReorderLevel { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
}

// ---- Pipeline ---------------------------------------------------------------

public sealed class PipelineReportReadModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }

    public int OpenOpportunities { get; set; }
    public decimal OpenValue { get; set; }
    public int WonCount { get; set; }
    public decimal WonValue { get; set; }
    public int LostCount { get; set; }
    public decimal LostValue { get; set; }
    public int OverdueOpportunities { get; set; }
    public decimal? WinRate { get; set; }

    public List<ReportBarRow> Stages { get; set; } = new();

    public int LeadsCreated { get; set; }
    public int LeadsConverted { get; set; }
    public decimal? ConversionRate { get; set; }
    public List<ReportBarRow> LeadsByStatus { get; set; } = new();
    public List<ReportBarRow> LeadsBySource { get; set; } = new();

    public int ActivitiesLogged { get; set; }
    public int ActivitiesCompleted { get; set; }
    public List<ReportBarRow> ActivitiesByType { get; set; } = new();

    public int PendingFollowUps { get; set; }
    public int OverdueFollowUps { get; set; }
}

public sealed class OpportunityExportRowReadModel
{
    public string Name { get; set; } = string.Empty;
    public string Customer { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public decimal EstimatedValue { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ---- Customers --------------------------------------------------------------

public sealed class TopCustomerRowReadModel
{
    public int CustomerID { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Orders { get; set; }
    public decimal Total { get; set; }
    public DateTime LastPurchase { get; set; }
}

public sealed class CustomersReportReadModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }

    public int IdentifiedSalesCount { get; set; }
    public decimal IdentifiedSalesAmount { get; set; }
    public int WalkInSalesCount { get; set; }
    public decimal WalkInSalesAmount { get; set; }
    public int NewCustomers { get; set; }

    public List<TopCustomerRowReadModel> TopCustomers { get; set; } = new();
}

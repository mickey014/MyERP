namespace MyERP.Application.ReadModels.Dashboard
{
    /// <summary>The four POS dashboard tiles, read straight from the database.</summary>
    public class PosDashboardReadModel
    {
        public decimal TodaySalesTotal { get; set; }
        public int TodayTransactionCount { get; set; }
        public int ActiveProductCount { get; set; }
        public int LowStockCount { get; set; }
    }
}

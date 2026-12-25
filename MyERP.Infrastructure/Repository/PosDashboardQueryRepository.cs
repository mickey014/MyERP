using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Dashboard;
using MyERP.Application.ReadModels.Dashboard;
using MyERP.Domain.Enums;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of the POS dashboard. It only reads; the Terminal will write
    /// Sales later, and these tiles will pick them up automatically.
    /// </summary>
    public class PosDashboardQueryRepository : IPosDashboardQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public PosDashboardQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<PosDashboardReadModel> GetAsync(
            CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);

            var todaysSales = applicationDbContext.Sales
                .AsNoTracking()
                .Where(s =>
                    s.SaleDate >= today &&
                    s.SaleDate < tomorrow &&
                    s.Status != SaleStatus.Voided);

            var todaySalesTotal = await todaysSales
                .SumAsync(s => (decimal?)s.TotalAmount, cancellationToken) ?? 0m;

            var todayTransactionCount = await todaysSales
                .CountAsync(cancellationToken);

            var activeProductCount = await applicationDbContext.Products
                .CountAsync(p => p.IsActive, cancellationToken);

            // A product without a stock row is treated as zero on hand, which
            // is at or below its reorder level, so it counts as low stock.
            var lowStockCount = await applicationDbContext.Products
                .CountAsync(
                    p => p.IsActive &&
                         (p.Inventory == null || p.Inventory.QuantityOnHand <= p.ReorderLevel),
                    cancellationToken);

            return new PosDashboardReadModel
            {
                TodaySalesTotal = todaySalesTotal,
                TodayTransactionCount = todayTransactionCount,
                ActiveProductCount = activeProductCount,
                LowStockCount = lowStockCount
            };
        }
    }
}

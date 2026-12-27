using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Reports;
using MyERP.Application.ReadModels.Reports;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.ValueObjects;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository;

/// <summary>
/// Read side of the Reports module. Sales-based figures are computed from one
/// slim sale load per range so the same sale is never counted two different
/// ways; snapshots (stock, opportunities, follow-ups) are read as they stand.
/// </summary>
public sealed class ReportQueryRepository : IReportQueryRepository
{
    private const string CashMethod = "Cash";

    private readonly ApplicationDbContext applicationDbContext;

    public ReportQueryRepository(ApplicationDbContext applicationDbContext)
    {
        this.applicationDbContext = applicationDbContext;
    }

    // ---- Sales ------------------------------------------------------------------

    public async Task<SalesReportReadModel> GetSalesReportAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = period.FromUtc;
        var toUtc = period.ToUtc;

        var rows = await LoadSalesAsync(fromUtc, toUtc, cancellationToken);
        var live = rows.Where(s => s.Status != SaleStatus.Voided).ToList();
        var voided = rows.Where(s => s.Status == SaleStatus.Voided).ToList();

        var report = new SalesReportReadModel
        {
            From = period.From,
            To = period.To,
            TransactionCount = live.Count,
            GrossSales = live.Sum(s => s.SubTotal),
            Discounts = live.Sum(s => s.DiscountAmount),
            Tax = live.Sum(s => s.TaxAmount),
            NetSales = live.Sum(s => s.TotalAmount),
            VoidedCount = voided.Count,
            VoidedAmount = voided.Sum(s => s.TotalAmount)
        };

        report.AverageSale = live.Count == 0 ? 0m : report.NetSales / live.Count;

        var refundAmounts = await applicationDbContext.SaleReturns.AsNoTracking()
            .Where(r => r.ReturnDate >= fromUtc && r.ReturnDate < toUtc)
            .Select(r => r.TotalRefundAmount)
            .ToListAsync(cancellationToken);
        report.Refunds = refundAmounts.Sum();

        // One row per calendar day in the range — including days with no
        // sales — grouped by the local date, since sales are stored in UTC.
        var byDay = live
            .GroupBy(s => ReportPeriod.ToLocalDate(s.SaleDate))
            .ToDictionary(g => g.Key, g => (Count: g.Count(), Total: g.Sum(x => x.TotalAmount)));

        foreach (var day in period.Days())
        {
            byDay.TryGetValue(day, out var value);
            report.Daily.Add(new DailySalesRowReadModel
            {
                Date = day,
                Count = value.Count,
                Total = value.Total
            });
        }

        report.PaymentMethods = await BuildPaymentMethodsAsync(fromUtc, toUtc, live, cancellationToken);
        report.TopProducts = await BuildTopProductsAsync(fromUtc, toUtc, cancellationToken);
        report.Cashiers = await BuildCashiersAsync(live, cancellationToken);

        return report;
    }

    /// <summary>
    /// Payment.Amount is what the customer handed over, so a P500 note for a
    /// P350 sale is recorded as P500 cash. Change given back is deducted from
    /// Cash (change is always handed back as cash).
    /// </summary>
    private async Task<List<ReportBarRow>> BuildPaymentMethodsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        List<Sale> live,
        CancellationToken cancellationToken)
    {
        var payments = await applicationDbContext.Payments.AsNoTracking()
            .Where(p =>
                p.Sale.SaleDate >= fromUtc &&
                p.Sale.SaleDate < toUtc &&
                p.Sale.Status != SaleStatus.Voided)
            .Select(p => new { p.SaleID, Method = p.PaymentMethod.Name, p.Amount })
            .ToListAsync(cancellationToken);

        var saleTotals = live.ToDictionary(s => s.SaleID, s => s.TotalAmount);
        var byMethod = new Dictionary<string, decimal>();

        foreach (var salePayments in payments.GroupBy(p => p.SaleID))
        {
            var tendered = salePayments.Sum(p => p.Amount);
            var change = Math.Max(0m, tendered - saleTotals.GetValueOrDefault(salePayments.Key));

            foreach (var payment in salePayments)
            {
                var applied = payment.Amount;

                if (change > 0 && payment.Method == CashMethod)
                {
                    var take = Math.Min(change, applied);
                    applied -= take;
                    change -= take;
                }

                byMethod[payment.Method] = byMethod.GetValueOrDefault(payment.Method) + applied;
            }
        }

        return byMethod
            .OrderByDescending(kv => kv.Value)
            .Select(kv => new ReportBarRow { Label = kv.Key, Amount = kv.Value })
            .ToList();
    }

    private async Task<List<ReportBarRow>> BuildTopProductsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        var lines = await applicationDbContext.SaleItems.AsNoTracking()
            .Where(si =>
                si.Sale.SaleDate >= fromUtc &&
                si.Sale.SaleDate < toUtc &&
                si.Sale.Status != SaleStatus.Voided)
            .Select(si => new
            {
                si.ProductID,
                ProductName = si.Product.Name,
                si.Quantity,
                si.LineTotal
            })
            .ToListAsync(cancellationToken);

        return lines
            .GroupBy(line => new { line.ProductID, line.ProductName })
            .Select(g => new ReportBarRow
            {
                Label = g.Key.ProductName,
                Quantity = g.Sum(line => line.Quantity),
                Amount = g.Sum(line => line.LineTotal)
            })
            .OrderByDescending(row => row.Amount)
            .Take(10)
            .ToList();
    }

    private async Task<List<ReportBarRow>> BuildCashiersAsync(
        List<Sale> live,
        CancellationToken cancellationToken)
    {
        var groups = live
            .GroupBy(s => s.CashierUserID)
            .Select(g => new
            {
                Id = g.Key,
                Count = g.Count(),
                Total = g.Sum(s => s.TotalAmount)
            })
            .OrderByDescending(g => g.Total)
            .ToList();

        var ids = groups.Where(g => g.Id != null).Select(g => g.Id!).ToList();

        var users = await applicationDbContext.Users.AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .Select(u => new { u.Id, u.FullName, u.Email })
            .ToListAsync(cancellationToken);

        var nameById = users.ToDictionary(
            u => u.Id,
            u => !string.IsNullOrWhiteSpace(u.FullName) ? u.FullName : (u.Email ?? "Unknown"));

        return groups
            .Select(g => new ReportBarRow
            {
                Label = g.Id is not null && nameById.TryGetValue(g.Id, out var name)
                    ? name
                    : "Unknown",
                Amount = g.Total,
                Count = g.Count
            })
            .ToList();
    }

    // ---- Inventory ---------------------------------------------------------------

    public async Task<InventoryReportReadModel> GetInventoryReportAsync(
        CancellationToken cancellationToken = default)
    {
        var stock = await LoadStockAsync(cancellationToken);

        var categories = stock
            .GroupBy(s => s.Category)
            .Select(g => new CategoryStockRowReadModel
            {
                Category = g.Key,
                Products = g.Count(),
                Units = g.Sum(s => (decimal)s.OnHand),
                CostValue = g.Sum(s => s.OnHand * s.CostPrice),
                RetailValue = g.Sum(s => s.OnHand * s.SellingPrice)
            })
            .OrderByDescending(c => c.CostValue)
            .ToList();

        return new InventoryReportReadModel
        {
            ProductCount = stock.Count,
            UnitsOnHand = stock.Sum(s => (decimal)s.OnHand),
            CostValue = stock.Sum(s => s.OnHand * s.CostPrice),
            RetailValue = stock.Sum(s => s.OnHand * s.SellingPrice),
            OutOfStockCount = stock.Count(s => s.OnHand <= 0),
            LowStockCount = stock.Count(s => s.OnHand > 0 && s.OnHand <= s.ReorderLevel),
            Categories = categories,
            LowStock = stock
                .Where(s => s.OnHand <= s.ReorderLevel)
                .OrderBy(s => s.OnHand)
                .ThenBy(s => s.Name)
                .Select(s => new LowStockRowReadModel
                {
                    ProductID = s.ProductID,
                    SKU = s.SKU,
                    Name = s.Name,
                    Category = s.Category,
                    OnHand = s.OnHand,
                    ReorderLevel = s.ReorderLevel
                })
                .ToList()
        };
    }

    public Task<List<StockExportRowReadModel>> GetStockListAsync(
        CancellationToken cancellationToken = default)
        => LoadStockAsync(cancellationToken);

    /// <summary>
    /// Active products, including products that have no stock row yet (shown
    /// with zero on hand), so inventory reporting matches the rest of POS.
    /// </summary>
    private Task<List<StockExportRowReadModel>> LoadStockAsync(CancellationToken cancellationToken)
    {
        return applicationDbContext.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new StockExportRowReadModel
            {
                ProductID = p.ProductID,
                SKU = p.SKU,
                Name = p.Name,
                Category = p.Category.Name,
                OnHand = p.Inventory != null ? p.Inventory.QuantityOnHand : 0,
                ReorderLevel = p.ReorderLevel,
                CostPrice = p.CostPrice,
                SellingPrice = p.SellingPrice
            })
            .ToListAsync(cancellationToken);
    }

    // ---- Pipeline ------------------------------------------------------------------

    public async Task<PipelineReportReadModel> GetPipelineReportAsync(
        ReportPeriod period,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = period.FromUtc;
        var toUtc = period.ToUtc;
        var today = Domain.Common.BusinessTime.Today;

        var report = new PipelineReportReadModel
        {
            From = period.From,
            To = period.To
        };

        // Opportunities: where things stand right now.
        var stages = await applicationDbContext.OpportunityStages.AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .ToListAsync(cancellationToken);

        var opportunities = await applicationDbContext.Opportunities.AsNoTracking()
            .Select(o => new { o.OpportunityStageID, o.EstimatedValue, o.ExpectedCloseDate })
            .ToListAsync(cancellationToken);

        var stageRows = new List<ReportBarRow>();
        foreach (var stage in stages)
        {
            var inStage = opportunities
                .Where(o => o.OpportunityStageID == stage.OpportunityStageID)
                .ToList();
            var value = inStage.Sum(o => o.EstimatedValue);

            stageRows.Add(new ReportBarRow
            {
                Label = stage.Name,
                Count = inStage.Count,
                Amount = value
            });

            // Matched by stage name, like the CRM dashboard and pipeline board.
            if (stage.Name == OpportunityStage.WonName)
            {
                report.WonCount = inStage.Count;
                report.WonValue = value;
            }
            else if (stage.Name == OpportunityStage.LostName)
            {
                report.LostCount = inStage.Count;
                report.LostValue = value;
            }
            else
            {
                report.OpenOpportunities += inStage.Count;
                report.OpenValue += value;
                report.OverdueOpportunities += inStage.Count(o =>
                    o.ExpectedCloseDate.HasValue && o.ExpectedCloseDate.Value.Date < today);
            }
        }

        report.Stages = stageRows;

        var closed = report.WonCount + report.LostCount;
        report.WinRate = closed == 0
            ? null
            : (decimal)report.WonCount / closed * 100;

        // Leads created in the range.
        var statuses = await applicationDbContext.LeadStatuses.AsNoTracking()
            .OrderBy(s => s.SortOrder)
            .ToListAsync(cancellationToken);

        var leads = await applicationDbContext.Leads.AsNoTracking()
            .Where(l => l.CreatedAt >= fromUtc && l.CreatedAt < toUtc)
            .Select(l => new
            {
                l.LeadStatusID,
                Source = l.LeadSource != null ? l.LeadSource.Name : null
            })
            .ToListAsync(cancellationToken);

        report.LeadsCreated = leads.Count;

        var statusRows = statuses
            .Select(s => new ReportBarRow
            {
                Label = s.Name,
                Count = leads.Count(l => l.LeadStatusID == s.LeadStatusID)
            })
            .ToList();

        foreach (var row in statusRows)
        {
            row.Amount = row.Count ?? 0;
        }

        report.LeadsConverted = statusRows
            .Where(r => r.Label == LeadStatus.ConvertedName)
            .Sum(r => r.Count ?? 0);
        report.ConversionRate = report.LeadsCreated == 0
            ? null
            : (decimal)report.LeadsConverted / report.LeadsCreated * 100;
        report.LeadsByStatus = statusRows;

        report.LeadsBySource = leads
            .GroupBy(l => l.Source ?? "(Unknown)")
            .OrderByDescending(g => g.Count())
            .Select(g => new ReportBarRow
            {
                Label = g.Key,
                Count = g.Count(),
                Amount = g.Count()
            })
            .ToList();

        // Activities logged in the range. Activity dates are the user's own
        // local date/time, so they are compared as-is, not as UTC.
        var rangeStart = period.From;
        var rangeEnd = period.LocalEndExclusive;

        var activities = await applicationDbContext.Activities.AsNoTracking()
            .Where(a => a.ActivityDate >= rangeStart && a.ActivityDate < rangeEnd)
            .Select(a => new { Type = a.ActivityType.Name, a.IsCompleted })
            .ToListAsync(cancellationToken);

        report.ActivitiesLogged = activities.Count;
        report.ActivitiesCompleted = activities.Count(a => a.IsCompleted);
        report.ActivitiesByType = activities
            .GroupBy(a => a.Type)
            .OrderByDescending(g => g.Count())
            .Select(g => new ReportBarRow
            {
                Label = g.Key,
                Count = g.Count(),
                Amount = g.Count()
            })
            .ToList();

        // Follow-ups: where things stand right now.
        report.PendingFollowUps = await applicationDbContext.FollowUps
            .CountAsync(f => !f.IsCompleted, cancellationToken);
        report.OverdueFollowUps = await applicationDbContext.FollowUps
            .CountAsync(f => !f.IsCompleted && f.DueDate < today, cancellationToken);

        return report;
    }

    public async Task<List<OpportunityExportRowReadModel>> GetOpportunityListAsync(
        CancellationToken cancellationToken = default)
    {
        return await applicationDbContext.Opportunities.AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OpportunityExportRowReadModel
            {
                Name = o.Name,
                Customer = o.Customer.FirstName + " " + o.Customer.LastName,
                Stage = o.OpportunityStage.Name,
                EstimatedValue = o.EstimatedValue,
                ExpectedCloseDate = o.ExpectedCloseDate,
                CreatedAt = o.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    // ---- Customers -------------------------------------------------------------------

    public async Task<CustomersReportReadModel> GetCustomersReportAsync(
        ReportPeriod period,
        int top,
        CancellationToken cancellationToken = default)
    {
        var fromUtc = period.FromUtc;
        var toUtc = period.ToUtc;

        var live = (await LoadSalesAsync(fromUtc, toUtc, cancellationToken))
            .Where(s => s.Status != SaleStatus.Voided)
            .ToList();

        var identified = live.Where(s => s.CustomerID.HasValue).ToList();
        var walkIn = live.Where(s => !s.CustomerID.HasValue).ToList();

        var report = new CustomersReportReadModel
        {
            From = period.From,
            To = period.To,
            IdentifiedSalesCount = identified.Count,
            IdentifiedSalesAmount = identified.Sum(s => s.TotalAmount),
            WalkInSalesCount = walkIn.Count,
            WalkInSalesAmount = walkIn.Sum(s => s.TotalAmount),
            NewCustomers = await applicationDbContext.Customers
                .CountAsync(c => c.CreatedAt >= fromUtc && c.CreatedAt < toUtc, cancellationToken)
        };

        var groupedQuery = identified
            .GroupBy(s => s.CustomerID!.Value)
            .Select(g => new
            {
                Id = g.Key,
                Orders = g.Count(),
                Total = g.Sum(s => s.TotalAmount),
                Last = g.Max(s => s.SaleDate)
            })
            .OrderByDescending(g => g.Total);

        var groups = (top == int.MaxValue ? groupedQuery : groupedQuery.Take(top)).ToList();
        var ids = groups.Select(g => g.Id).ToList();

        var customers = await applicationDbContext.Customers.AsNoTracking()
            .Where(c => ids.Contains(c.CustomerID))
            .Select(c => new { c.CustomerID, c.FirstName, c.LastName })
            .ToListAsync(cancellationToken);

        var nameById = customers.ToDictionary(
            c => c.CustomerID,
            c => $"{c.FirstName} {c.LastName}".Trim());

        report.TopCustomers = groups
            .Select(g => new TopCustomerRowReadModel
            {
                CustomerID = g.Id,
                Name = nameById.GetValueOrDefault(g.Id, "Unknown"),
                Orders = g.Orders,
                Total = g.Total,
                LastPurchase = ReportPeriod.ToLocalDate(g.Last)
            })
            .ToList();

        return report;
    }

    // ---- shared ------------------------------------------------------------------------

    private async Task<List<Sale>> LoadSalesAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken)
    {
        return await applicationDbContext.Sales.AsNoTracking()
            .Where(s => s.SaleDate >= fromUtc && s.SaleDate < toUtc)
            .ToListAsync(cancellationToken);
    }
}

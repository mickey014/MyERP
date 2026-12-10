using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Dashboard;
using MyERP.Application.ReadModels.Dashboard;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of the CRM dashboard. Leads, opportunities, and follow-ups
    /// have no CRUD screens yet, so their tiles count whatever the tables hold
    /// (normally nothing) and start reporting real numbers once those phases land.
    /// </summary>
    public class CrmDashboardQueryRepository : ICrmDashboardQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public CrmDashboardQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<CrmDashboardReadModel> GetAsync(
            CancellationToken cancellationToken = default)
        {
            var newSince = DateTime.UtcNow.AddDays(-30);

            var totalCustomers = await applicationDbContext.Customers
                .AsNoTracking()
                .CountAsync(customer => customer.IsActive, cancellationToken);

            var newCustomers = await applicationDbContext.Customers
                .AsNoTracking()
                .CountAsync(
                    customer => customer.IsActive && customer.CreatedAt >= newSince,
                    cancellationToken);

            var openLeads = await applicationDbContext.Leads
                .AsNoTracking()
                .CountAsync(
                    lead => lead.LeadStatus.Name != "Converted" &&
                            lead.LeadStatus.Name != "Lost",
                    cancellationToken);

            var openOpportunities = await applicationDbContext.Opportunities
                .AsNoTracking()
                .CountAsync(
                    opportunity => opportunity.OpportunityStage.Name != "Won" &&
                                   opportunity.OpportunityStage.Name != "Lost",
                    cancellationToken);

            var pendingFollowUps = await applicationDbContext.FollowUps
                .AsNoTracking()
                .CountAsync(followUp => !followUp.IsCompleted, cancellationToken);

            return new CrmDashboardReadModel
            {
                TotalCustomers = totalCustomers,
                NewCustomersLast30Days = newCustomers,
                OpenLeads = openLeads,
                OpenOpportunities = openOpportunities,
                PendingFollowUps = pendingFollowUps
            };
        }
    }
}

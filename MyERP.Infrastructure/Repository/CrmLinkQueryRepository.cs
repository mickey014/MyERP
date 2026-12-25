using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Crm;
using MyERP.Application.ReadModels.Crm;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of the three CRM links Activities and Follow-ups share. No
    /// domain objects: rows are projected straight into the dropdown models.
    /// </summary>
    public class CrmLinkQueryRepository : ICrmLinkQueryRepository
    {
        /// <summary>Same simplification as the other CRM lookups: newest 300 rows.</summary>
        private const int OptionLimit = 300;

        private readonly ApplicationDbContext applicationDbContext;

        public CrmLinkQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<CrmLinkOptionsReadModel> GetOptionsAsync(
            int? customerId = null,
            int? leadId = null,
            int? opportunityId = null,
            CancellationToken cancellationToken = default)
        {
            // Inactive customers (and closed leads/deals) are hidden unless one
            // is already selected, so a pre-filled link is never silently lost.
            var customers = await applicationDbContext.Customers
                .AsNoTracking()
                .Where(customer =>
                    customer.IsActive ||
                    (customerId.HasValue && customer.CustomerID == customerId.Value))
                .OrderBy(customer => customer.FirstName)
                .ThenBy(customer => customer.LastName)
                .Select(customer => new CrmCustomerOptionReadModel
                {
                    Id = customer.CustomerID,
                    Name = customer.FirstName + " " + customer.LastName,
                    IsActive = customer.IsActive
                })
                .ToListAsync(cancellationToken);

            foreach (var customer in customers)
            {
                customer.Name = customer.Name.Trim();
            }

            var leads = await applicationDbContext.Leads
                .AsNoTracking()
                .Where(lead =>
                    (lead.LeadStatus.Name != LeadStatus.ConvertedName &&
                     lead.LeadStatus.Name != LeadStatus.LostName) ||
                    (leadId.HasValue && lead.LeadID == leadId.Value))
                .OrderBy(lead => lead.LeadName)
                .Take(OptionLimit)
                .Select(lead => new CrmLeadOptionReadModel
                {
                    Id = lead.LeadID,
                    Name = lead.LeadName,
                    StatusName = lead.LeadStatus.Name
                })
                .ToListAsync(cancellationToken);

            var opportunities = await applicationDbContext.Opportunities
                .AsNoTracking()
                .Where(opportunity =>
                    (opportunity.OpportunityStage.Name != OpportunityStage.WonName &&
                     opportunity.OpportunityStage.Name != OpportunityStage.LostName) ||
                    (opportunityId.HasValue && opportunity.OpportunityID == opportunityId.Value))
                .OrderBy(opportunity => opportunity.Name)
                .Take(OptionLimit)
                .Select(opportunity => new CrmOpportunityOptionReadModel
                {
                    Id = opportunity.OpportunityID,
                    Name = opportunity.Name,
                    CustomerName = opportunity.Customer.FirstName + " " + opportunity.Customer.LastName
                })
                .ToListAsync(cancellationToken);

            foreach (var opportunity in opportunities)
            {
                opportunity.CustomerName = opportunity.CustomerName.Trim();
            }

            return new CrmLinkOptionsReadModel
            {
                Customers = customers,
                Leads = leads,
                Opportunities = opportunities
            };
        }
    }
}

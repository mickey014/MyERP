using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Opportunities;
using MyERP.Application.ReadModels.Opportunities;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Opportunities. No domain objects, no change tracking: rows
    /// are projected by EF straight into the read models the board and form ask
    /// for. Writes go through <see cref="OpportunityRepository"/>.
    /// </summary>
    public class OpportunityQueryRepository : IOpportunityQueryRepository
    {
        /// <summary>Same simplification as the other pipeline lists: newest 500 rows.</summary>
        private const int BoardLimit = 500;

        private readonly ApplicationDbContext applicationDbContext;

        public OpportunityQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<OpportunityBoardReadModel> GetBoardAsync(
            string? search = null,
            string? assignedTo = null,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Opportunities
                .AsNoTracking();

            if (!string.IsNullOrWhiteSpace(assignedTo))
            {
                var ownerId = assignedTo.Trim();
                query = query.Where(opportunity => opportunity.AssignedTo == ownerId);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(opportunity =>
                    opportunity.Name.Contains(term) ||
                    opportunity.Customer.FirstName.Contains(term) ||
                    opportunity.Customer.LastName.Contains(term) ||
                    (opportunity.Customer.CompanyName != null &&
                     opportunity.Customer.CompanyName.Contains(term)));
            }

            var cards = await query
                .OrderByDescending(opportunity => opportunity.CreatedAt)
                .Take(BoardLimit)
                .Select(opportunity => new OpportunityCardReadModel
                {
                    OpportunityID = opportunity.OpportunityID,
                    Name = opportunity.Name,
                    CustomerID = opportunity.CustomerID,
                    CustomerName = opportunity.Customer.FirstName + " " + opportunity.Customer.LastName,
                    EstimatedValue = opportunity.EstimatedValue,
                    ExpectedCloseDate = opportunity.ExpectedCloseDate,
                    OpportunityStageID = opportunity.OpportunityStageID,
                    AssignedTo = opportunity.AssignedTo
                })
                .ToListAsync(cancellationToken);

            foreach (var card in cards)
            {
                card.CustomerName = card.CustomerName.Trim();
            }

            // Start from the stage table so an empty stage still gets a column.
            var stages = await applicationDbContext.OpportunityStages
                .AsNoTracking()
                .OrderBy(stage => stage.SortOrder)
                .Select(stage => new OpportunityOptionReadModel
                {
                    Id = stage.OpportunityStageID,
                    Name = stage.Name
                })
                .ToListAsync(cancellationToken);

            var today = Domain.Common.BusinessTime.Today;

            var columns = stages.Select(stage =>
            {
                var stageCards = cards
                    .Where(card => card.OpportunityStageID == stage.Id)
                    .ToList();

                var isClosed = stage.Name is OpportunityStage.WonName or OpportunityStage.LostName;

                foreach (var card in stageCards)
                {
                    card.IsOverdue = !isClosed &&
                        card.ExpectedCloseDate.HasValue &&
                        card.ExpectedCloseDate.Value.Date < today;
                }

                return new OpportunityColumnReadModel
                {
                    OpportunityStageID = stage.Id,
                    Name = stage.Name,
                    IsClosed = isClosed,
                    TotalValue = stageCards.Sum(card => card.EstimatedValue),
                    Cards = stageCards
                };
            }).ToList();

            var open = columns.Where(column => !column.IsClosed).ToList();

            return new OpportunityBoardReadModel
            {
                OpenCount = open.Sum(column => column.Cards.Count),
                OpenValue = open.Sum(column => column.TotalValue),
                WonValue = columns
                    .Where(column => column.Name == OpportunityStage.WonName)
                    .Sum(column => column.TotalValue),
                Columns = columns
            };
        }

        public async Task<OpportunityReadModel?> GetByIdAsync(
            int opportunityId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Opportunities
                .AsNoTracking()
                .Where(opportunity => opportunity.OpportunityID == opportunityId)
                .Select(opportunity => new OpportunityReadModel
                {
                    OpportunityID = opportunity.OpportunityID,
                    CustomerID = opportunity.CustomerID,
                    Name = opportunity.Name,
                    OpportunityStageID = opportunity.OpportunityStageID,
                    EstimatedValue = opportunity.EstimatedValue,
                    ExpectedCloseDate = opportunity.ExpectedCloseDate,
                    Description = opportunity.Description,
                    AssignedTo = opportunity.AssignedTo
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<OpportunityFormOptionsReadModel> GetFormOptionsAsync(
            int? includeCustomerId = null,
            CancellationToken cancellationToken = default)
        {
            var stages = await applicationDbContext.OpportunityStages
                .AsNoTracking()
                .OrderBy(stage => stage.SortOrder)
                .Select(stage => new OpportunityOptionReadModel
                {
                    Id = stage.OpportunityStageID,
                    Name = stage.Name
                })
                .ToListAsync(cancellationToken);

            var customers = await applicationDbContext.Customers
                .AsNoTracking()
                .Where(customer =>
                    customer.IsActive ||
                    (includeCustomerId.HasValue && customer.CustomerID == includeCustomerId.Value))
                .OrderBy(customer => customer.FirstName)
                .ThenBy(customer => customer.LastName)
                .Select(customer => new CustomerOptionReadModel
                {
                    Id = customer.CustomerID,
                    Name = customer.FirstName + " " + customer.LastName,
                    CustomerCode = customer.CustomerCode,
                    IsActive = customer.IsActive
                })
                .ToListAsync(cancellationToken);

            foreach (var customer in customers)
            {
                customer.Name = customer.Name.Trim();
            }

            return new OpportunityFormOptionsReadModel
            {
                Stages = stages,
                Customers = customers
            };
        }
    }
}

using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Customers;
using MyERP.Application.ReadModels.Customers;
using MyERP.Domain.Enums;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of Customers. Rows are projected straight into read models;
    /// the profile reads the POS Sales table too, because both modules share
    /// one Customers/Sales pair rather than keeping separate copies.
    /// </summary>
    public class CustomerQueryRepository : ICustomerQueryRepository
    {
        private readonly ApplicationDbContext applicationDbContext;

        public CustomerQueryRepository(ApplicationDbContext applicationDbContext)
        {
            this.applicationDbContext = applicationDbContext;
        }

        public async Task<IReadOnlyList<CustomerReadModel>> GetAllAsync(
            string? search = null,
            bool includeInactive = true,
            CancellationToken cancellationToken = default)
        {
            var query = applicationDbContext.Customers
                .AsNoTracking();

            if (!includeInactive)
            {
                query = query.Where(customer => customer.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(customer =>
                    customer.FirstName.Contains(term) ||
                    customer.LastName.Contains(term) ||
                    customer.CustomerCode.Contains(term) ||
                    (customer.Phone != null && customer.Phone.Contains(term)) ||
                    (customer.Email != null && customer.Email.Contains(term)) ||
                    (customer.CompanyName != null && customer.CompanyName.Contains(term)));
            }

            return await query
                .OrderBy(customer => customer.FirstName)
                .ThenBy(customer => customer.LastName)
                .Select(customer => new CustomerReadModel
                {
                    CustomerID = customer.CustomerID,
                    CustomerCode = customer.CustomerCode,
                    FirstName = customer.FirstName,
                    LastName = customer.LastName,
                    CompanyName = customer.CompanyName,
                    Email = customer.Email,
                    Phone = customer.Phone,
                    Address = customer.Address,
                    City = customer.City,
                    IsActive = customer.IsActive,
                    CreatedAt = customer.CreatedAt,
                    UpdatedAt = customer.UpdatedAt
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<CustomerReadModel?> GetByIdAsync(
            int customerId,
            CancellationToken cancellationToken = default)
        {
            return await applicationDbContext.Customers
                .AsNoTracking()
                .Where(customer => customer.CustomerID == customerId)
                .Select(customer => new CustomerReadModel
                {
                    CustomerID = customer.CustomerID,
                    CustomerCode = customer.CustomerCode,
                    FirstName = customer.FirstName,
                    LastName = customer.LastName,
                    CompanyName = customer.CompanyName,
                    Email = customer.Email,
                    Phone = customer.Phone,
                    Address = customer.Address,
                    City = customer.City,
                    IsActive = customer.IsActive,
                    CreatedAt = customer.CreatedAt,
                    UpdatedAt = customer.UpdatedAt
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<CustomerProfileReadModel?> GetProfileAsync(
            int customerId,
            CancellationToken cancellationToken = default)
        {
            var today = Domain.Common.BusinessTime.Today;

            return await applicationDbContext.Customers
                .AsNoTracking()
                .AsSplitQuery()
                .Where(customer => customer.CustomerID == customerId)
                .Select(customer => new CustomerProfileReadModel
                {
                    CustomerID = customer.CustomerID,
                    CustomerCode = customer.CustomerCode,
                    FirstName = customer.FirstName,
                    LastName = customer.LastName,
                    CompanyName = customer.CompanyName,
                    Email = customer.Email,
                    Phone = customer.Phone,
                    Address = customer.Address,
                    City = customer.City,
                    IsActive = customer.IsActive,
                    CreatedAt = customer.CreatedAt,
                    TotalPurchases = customer.Sales
                        .Where(sale => sale.Status != SaleStatus.Voided)
                        .Sum(sale => (decimal?)sale.TotalAmount) ?? 0m,
                    OrderCount = customer.Sales
                        .Count(sale => sale.Status != SaleStatus.Voided),
                    LastPurchaseDate = customer.Sales
                        .Where(sale => sale.Status != SaleStatus.Voided)
                        .Max(sale => (DateTime?)sale.SaleDate),
                    RecentSales = customer.Sales
                        .OrderByDescending(sale => sale.SaleDate)
                        .Take(20)
                        .Select(sale => new CustomerSaleReadModel
                        {
                            SaleID = sale.SaleID,
                            InvoiceNumber = sale.InvoiceNumber,
                            SaleDate = sale.SaleDate,
                            TotalAmount = sale.TotalAmount,
                            Status = sale.Status
                        })
                        .ToList(),
                    Notes = customer.Notes
                        .OrderByDescending(note => note.CreatedAt)
                        .Select(note => new CustomerNoteReadModel
                        {
                            Note = note.Note,
                            CreatedBy = note.CreatedBy,
                            CreatedAt = note.CreatedAt
                        })
                        .ToList(),
                    Leads = customer.Leads
                        .OrderByDescending(lead => lead.CreatedAt)
                        .Select(lead => new CustomerLeadReadModel
                        {
                            LeadID = lead.LeadID,
                            LeadName = lead.LeadName,
                            StatusName = lead.LeadStatus.Name,
                            EstimatedValue = lead.EstimatedValue,
                            CreatedAt = lead.CreatedAt
                        })
                        .ToList(),
                    Opportunities = customer.Opportunities
                        .OrderByDescending(opportunity => opportunity.CreatedAt)
                        .Select(opportunity => new CustomerOpportunityReadModel
                        {
                            OpportunityID = opportunity.OpportunityID,
                            Name = opportunity.Name,
                            StageName = opportunity.OpportunityStage.Name,
                            EstimatedValue = opportunity.EstimatedValue,
                            ExpectedCloseDate = opportunity.ExpectedCloseDate
                        })
                        .ToList(),
                    Activities = customer.Activities
                        .OrderByDescending(activity => activity.ActivityDate)
                        .Take(20)
                        .Select(activity => new CustomerActivityReadModel
                        {
                            ActivityID = activity.ActivityID,
                            Subject = activity.Subject,
                            TypeName = activity.ActivityType.Name,
                            ActivityDate = activity.ActivityDate,
                            IsCompleted = activity.IsCompleted
                        })
                        .ToList(),
                    FollowUps = customer.FollowUps
                        .OrderBy(followUp => followUp.IsCompleted)
                        .ThenBy(followUp => followUp.DueDate)
                        .Take(20)
                        .Select(followUp => new CustomerFollowUpReadModel
                        {
                            FollowUpID = followUp.FollowUpID,
                            DueDate = followUp.DueDate,
                            Notes = followUp.Notes,
                            IsCompleted = followUp.IsCompleted,
                            IsOverdue = !followUp.IsCompleted && followUp.DueDate < today
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}

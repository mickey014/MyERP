using MyERP.Application.Dtos.Customers;
using MyERP.Application.ReadModels.Customers;

namespace MyERP.Web.Modules.CRM.ViewModels.Customers
{
    /// <summary>
    /// The only place that builds customer view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class CustomerViewModelMappings
    {
        public static CustomerItemViewModel ToItemViewModel(this CustomerReadModel customer) => new()
        {
            CustomerID = customer.CustomerID,
            CustomerCode = customer.CustomerCode,
            FullName = $"{customer.FirstName} {customer.LastName}",
            CompanyName = customer.CompanyName,
            Phone = customer.Phone,
            Email = customer.Email,
            IsActive = customer.IsActive
        };

        public static CustomerIndexViewModel ToIndexViewModel(
            this IEnumerable<CustomerReadModel> customers,
            string? search) => new()
        {
            Search = search,
            Items = customers.Select(customer => customer.ToItemViewModel()).ToList()
        };

        /// <summary>The Edit page, pre-filled with the customer as it is stored.</summary>
        public static CustomerFormViewModel ToFormViewModel(this CustomerReadModel customer) => new()
        {
            Id = customer.CustomerID,
            CustomerCode = customer.CustomerCode,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            CompanyName = customer.CompanyName,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            City = customer.City,
            IsActive = customer.IsActive
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static CustomerFormViewModel ToFormViewModel(
            this CustomerRequestDto request,
            int? customerId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = customerId,
            IdempotencyKey = idempotencyKey,
            FirstName = request.FirstName,
            LastName = request.LastName,
            CompanyName = request.CompanyName,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address,
            City = request.City,
            IsActive = request.IsActive
        };

        /// <summary>The profile page, with a fresh idempotency key for its note form.</summary>
        public static CustomerProfileViewModel ToProfileViewModel(
            this CustomerProfileReadModel profile,
            Guid addNoteIdempotencyKey,
            bool showPipelineTabs,
            bool canViewSaleDetails) => new()
        {
            CustomerID = profile.CustomerID,
            CustomerCode = profile.CustomerCode,
            FullName = $"{profile.FirstName} {profile.LastName}",
            CompanyName = profile.CompanyName,
            Email = profile.Email,
            Phone = profile.Phone,
            Address = profile.Address,
            City = profile.City,
            IsActive = profile.IsActive,
            CreatedAt = profile.CreatedAt,
            TotalPurchases = profile.TotalPurchases,
            OrderCount = profile.OrderCount,
            LastPurchaseDate = profile.LastPurchaseDate,
            ShowPipelineTabs = showPipelineTabs,
            CanViewSaleDetails = canViewSaleDetails,
            RecentSales = profile.RecentSales
                .Select(sale => new CustomerSaleRowViewModel
                {
                    SaleID = sale.SaleID,
                    InvoiceNumber = sale.InvoiceNumber,
                    SaleDate = sale.SaleDate,
                    TotalAmount = sale.TotalAmount,
                    Status = sale.Status
                })
                .ToList(),
            Notes = profile.Notes
                .Select(note => new CustomerNoteRowViewModel
                {
                    Note = note.Note,
                    CreatedBy = note.CreatedBy,
                    CreatedAt = note.CreatedAt
                })
                .ToList(),
            Leads = !showPipelineTabs ? [] : profile.Leads
                .Select(lead => new CustomerLeadRowViewModel
                {
                    LeadID = lead.LeadID,
                    LeadName = lead.LeadName,
                    StatusName = lead.StatusName,
                    EstimatedValue = lead.EstimatedValue,
                    CreatedAt = lead.CreatedAt
                })
                .ToList(),
            Opportunities = !showPipelineTabs ? [] : profile.Opportunities
                .Select(opportunity => new CustomerOpportunityRowViewModel
                {
                    OpportunityID = opportunity.OpportunityID,
                    Name = opportunity.Name,
                    StageName = opportunity.StageName,
                    EstimatedValue = opportunity.EstimatedValue,
                    ExpectedCloseDate = opportunity.ExpectedCloseDate
                })
                .ToList(),
            Activities = !showPipelineTabs ? [] : profile.Activities
                .Select(activity => new CustomerActivityRowViewModel
                {
                    ActivityID = activity.ActivityID,
                    Subject = activity.Subject,
                    TypeName = activity.TypeName,
                    ActivityDate = activity.ActivityDate,
                    IsCompleted = activity.IsCompleted
                })
                .ToList(),
            FollowUps = !showPipelineTabs ? [] : profile.FollowUps
                .Select(followUp => new CustomerFollowUpRowViewModel
                {
                    FollowUpID = followUp.FollowUpID,
                    DueDate = followUp.DueDate,
                    Notes = followUp.Notes,
                    IsCompleted = followUp.IsCompleted,
                    IsOverdue = followUp.IsOverdue
                })
                .ToList(),
            AddNoteIdempotencyKey = addNoteIdempotencyKey
        };
    }
}

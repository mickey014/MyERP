using MyERP.Domain.Enums;
using MyERP.Web.Modules.CRM.ViewModels.Leads;
using MyERP.Web.Modules.CRM.ViewModels.Opportunities;

namespace MyERP.Web.Modules.CRM.ViewModels.Customers
{
    /// <summary>
    /// The customer profile page: contact card, purchase summary from the
    /// shared POS sales, recent sales, and notes.
    /// </summary>
    public class CustomerProfileViewModel
    {
        public int CustomerID { get; set; }
        public string CustomerCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? City { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        public decimal TotalPurchases { get; set; }
        public int OrderCount { get; set; }
        public DateTime? LastPurchaseDate { get; set; }

        /// <summary>Leads, Opportunities, Activities, and Follow-ups tabs are for CRM.Full only.</summary>
        public bool ShowPipelineTabs { get; set; }

        /// <summary>Sale invoice links are only shown to roles that can enter POS.</summary>
        public bool CanViewSaleDetails { get; set; }

        public IReadOnlyList<CustomerSaleRowViewModel> RecentSales { get; set; } = [];
        public IReadOnlyList<CustomerNoteRowViewModel> Notes { get; set; } = [];
        public IReadOnlyList<CustomerLeadRowViewModel> Leads { get; set; } = [];
        public IReadOnlyList<CustomerOpportunityRowViewModel> Opportunities { get; set; } = [];
        public IReadOnlyList<CustomerActivityRowViewModel> Activities { get; set; } = [];
        public IReadOnlyList<CustomerFollowUpRowViewModel> FollowUps { get; set; } = [];

        /// <summary>A fresh key for the note form this page view renders.</summary>
        public Guid AddNoteIdempotencyKey { get; set; }
    }

    public class CustomerSaleRowViewModel
    {
        public long SaleID { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
        public SaleStatus Status { get; set; }
    }

    public class CustomerNoteRowViewModel
    {
        public string Note { get; set; } = string.Empty;
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>One row in the profile's Leads tab.</summary>
    public class CustomerLeadRowViewModel
    {
        public int LeadID { get; set; }
        public string LeadName { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public decimal? EstimatedValue { get; set; }
        public DateTime CreatedAt { get; set; }

        public string StatusCssClass => LeadStatusStyle.For(StatusName);
    }

    /// <summary>One row in the profile's Opportunities tab.</summary>
    public class CustomerOpportunityRowViewModel
    {
        public int OpportunityID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string StageName { get; set; } = string.Empty;
        public decimal EstimatedValue { get; set; }
        public DateTime? ExpectedCloseDate { get; set; }

        public string StageCssClass => OpportunityStageStyle.For(StageName);
    }

    /// <summary>One row in the profile's Activities tab.</summary>
    public class CustomerActivityRowViewModel
    {
        public long ActivityID { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public DateTime ActivityDate { get; set; }
        public bool IsCompleted { get; set; }
    }

    /// <summary>One row in the profile's Follow-ups tab.</summary>
    public class CustomerFollowUpRowViewModel
    {
        public int FollowUpID { get; set; }
        public DateTime DueDate { get; set; }
        public string? Notes { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsOverdue { get; set; }
    }
}

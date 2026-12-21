using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Leads
{
    /// <summary>The CRM leads list and its pipeline chips.</summary>
    public class LeadIndexViewModel
    {
        public string PageTitle => "Leads";

        public string PageDescription =>
            "Prospects moving through New → Contacted → Qualified, ending in Converted or Lost.";

        public string? Search { get; set; }

        public int? StatusId { get; set; }

        public bool Mine { get; set; }

        public int TotalCount { get; set; }

        public IReadOnlyList<LeadStatusFilterViewModel> StatusFilters { get; set; } = [];

        public IReadOnlyList<LeadItemViewModel> Items { get; set; } = [];
    }

    /// <summary>One clickable status chip above the list.</summary>
    public class LeadStatusFilterViewModel
    {
        public int LeadStatusID { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    /// <summary>One row in the leads table.</summary>
    public class LeadItemViewModel
    {
        public int LeadID { get; set; }
        public string LeadName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? SourceName { get; set; }
        public decimal? EstimatedValue { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int? CustomerID { get; set; }
        public string? OwnerName { get; set; }

        /// <summary>
        /// One-time key for this row's convert action, issued when the list is
        /// shown, so a double submit converts the lead only once.
        /// </summary>
        public Guid ConversionIdempotencyKey { get; set; }

        public bool IsConverted => StatusName == LeadStatus.ConvertedName;

        public string StatusCssClass => LeadStatusStyle.For(StatusName);
    }
}

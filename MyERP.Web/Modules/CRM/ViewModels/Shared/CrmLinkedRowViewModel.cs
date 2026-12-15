namespace MyERP.Web.Modules.CRM.ViewModels.Shared
{
    /// <summary>
    /// What an Activity or Follow-up is attached to. Rows in both lists derive
    /// from this so one partial (_LinkedTo) can render the chips, and the Edit
    /// forms can show the links as plain text.
    /// </summary>
    public abstract class CrmLinkedRowViewModel
    {
        public int? CustomerID { get; set; }
        public string? CustomerName { get; set; }
        public int? LeadID { get; set; }
        public string? LeadName { get; set; }
        public int? OpportunityID { get; set; }
        public string? OpportunityName { get; set; }

        /// <summary>Plain-text description of the links, for the Edit pages.</summary>
        public string LinkSummary
        {
            get
            {
                var parts = new List<string>();

                if (CustomerID.HasValue)
                {
                    parts.Add($"Customer: {CustomerName}".Trim());
                }

                if (LeadID.HasValue)
                {
                    parts.Add($"Lead: {LeadName}".Trim());
                }

                if (OpportunityID.HasValue)
                {
                    parts.Add($"Opportunity: {OpportunityName}".Trim());
                }

                return parts.Count == 0
                    ? "Not linked to anything"
                    : string.Join(" · ", parts);
            }
        }
    }
}

namespace MyERP.Domain.Entities
{
    /// <summary>Lookup table: New, Contacted, Qualified, Unqualified, Converted, Lost.</summary>
    public class LeadStatus
    {
        /// <summary>The status a lead ends in once it becomes a customer.</summary>
        public const string ConvertedName = "Converted";

        /// <summary>The other terminal status; a lost lead is no longer active.</summary>
        public const string LostName = "Lost";

        public int LeadStatusID { get; set; }

        public string Name { get; set; } = string.Empty;

        /// <summary>Display order on the pipeline / status dropdown.</summary>
        public int SortOrder { get; set; }

        public ICollection<Lead> Leads { get; set; } = new List<Lead>();
    }
}

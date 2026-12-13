namespace MyERP.Domain.Entities
{
    public class OpportunityStage
    {
        /// <summary>The two stages that close a deal; everything else is still in play.</summary>
        public const string WonName = "Won";
        public const string LostName = "Lost";

        public int OpportunityStageID { get; set; }

        public string Name { get; set; } = string.Empty;

        /// <summary>Position on the visual pipeline board.</summary>
        public int SortOrder { get; set; }

        public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
    }

}

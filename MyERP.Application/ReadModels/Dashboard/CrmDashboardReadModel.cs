namespace MyERP.Application.ReadModels.Dashboard
{
    /// <summary>
    /// The five CRM dashboard tiles. Leads, opportunities, and follow-ups have
    /// no CRUD screens yet, so those counters honestly read zero until data
    /// exists for them.
    /// </summary>
    public class CrmDashboardReadModel
    {
        public int TotalCustomers { get; set; }
        public int NewCustomersLast30Days { get; set; }
        public int OpenLeads { get; set; }
        public int OpenOpportunities { get; set; }
        public int PendingFollowUps { get; set; }
    }
}

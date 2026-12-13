using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Leads
{
    /// <summary>Pill colours for a lead status, shared by the list and the profile tab.</summary>
    public static class LeadStatusStyle
    {
        public static string For(string statusName) => statusName switch
        {
            LeadStatus.ConvertedName => "status-pill--active",

            // The pipeline's two dead ends read as muted, like an inactive row.
            "Unqualified" or "Lost" => "status-pill--inactive",

            _ => "status-pill--info"
        };
    }
}

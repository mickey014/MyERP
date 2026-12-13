using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Opportunities
{
    /// <summary>Stage pill colours: Won reads as active, Lost as muted, the rest as in play.</summary>
    public static class OpportunityStageStyle
    {
        public static string For(string stageName) => stageName switch
        {
            OpportunityStage.WonName => "status-pill--active",
            OpportunityStage.LostName => "status-pill--inactive",
            _ => "status-pill--info"
        };
    }
}

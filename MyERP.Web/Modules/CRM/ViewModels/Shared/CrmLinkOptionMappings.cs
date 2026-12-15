using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.ReadModels.Crm;

namespace MyERP.Web.Modules.CRM.ViewModels.Shared
{
    /// <summary>
    /// Turns the three shared link option lists into dropdown items. The first
    /// item of each is "(None)", so a form can leave any or all links empty.
    /// </summary>
    public static class CrmLinkOptionMappings
    {
        public static (
            IReadOnlyList<SelectListItem> Customers,
            IReadOnlyList<SelectListItem> Leads,
            IReadOnlyList<SelectListItem> Opportunities) ToSelectLists(
            CrmLinkOptionsReadModel options,
            int? customerId,
            int? leadId,
            int? opportunityId)
        {
            var customers = new List<SelectListItem>
            {
                new("(None)", string.Empty, customerId is null)
            };

            customers.AddRange(options.Customers.Select(option => new SelectListItem(
                option.Name + (option.IsActive ? string.Empty : " (inactive)"),
                option.Id.ToString(),
                option.Id == customerId)));

            var leads = new List<SelectListItem>
            {
                new("(None)", string.Empty, leadId is null)
            };

            leads.AddRange(options.Leads.Select(option => new SelectListItem(
                $"{option.Name} ({option.StatusName})",
                option.Id.ToString(),
                option.Id == leadId)));

            var opportunities = new List<SelectListItem>
            {
                new("(None)", string.Empty, opportunityId is null)
            };

            opportunities.AddRange(options.Opportunities.Select(option => new SelectListItem(
                $"{option.Name} — {option.CustomerName}".Trim(),
                option.Id.ToString(),
                option.Id == opportunityId)));

            return (customers, leads, opportunities);
        }
    }
}

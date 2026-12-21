using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Dtos.Leads;
using MyERP.Application.ReadModels.Crm;
using MyERP.Application.ReadModels.Leads;
using MyERP.Web.Modules.CRM.ViewModels.Shared;

namespace MyERP.Web.Modules.CRM.ViewModels.Leads
{
    /// <summary>
    /// The only place that builds lead view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class LeadViewModelMappings
    {
        public static LeadIndexViewModel ToIndexViewModel(
            this LeadListReadModel list,
            string? search,
            int? statusId) => new()
        {
            Search = search,
            StatusId = statusId,
            Mine = list.Mine,
            TotalCount = list.TotalCount,
            StatusFilters = list.Statuses
                .Select(status => new LeadStatusFilterViewModel
                {
                    LeadStatusID = status.LeadStatusID,
                    Name = status.Name,
                    Count = status.Count
                })
                .ToList(),
            Items = list.Items
                .Select(lead => new LeadItemViewModel
                {
                    LeadID = lead.LeadID,
                    LeadName = lead.LeadName,
                    Email = lead.Email,
                    Phone = lead.Phone,
                    SourceName = lead.SourceName,
                    EstimatedValue = lead.EstimatedValue,
                    StatusName = lead.StatusName,
                    CreatedAt = lead.CreatedAt,
                    CustomerID = lead.CustomerID,
                    OwnerName = lead.OwnerName,

                    // A fresh key per row per page view: this page may convert
                    // each of these leads once, however often a row is clicked.
                    ConversionIdempotencyKey = Guid.NewGuid()
                })
                .ToList()
        };

        /// <summary>The Edit page, pre-filled with the lead as it is stored.</summary>
        public static LeadFormViewModel ToFormViewModel(this LeadReadModel lead) => new()
        {
            Id = lead.LeadID,
            CustomerId = lead.CustomerID,
            LeadName = lead.LeadName,
            Email = lead.Email,
            Phone = lead.Phone,
            LeadSourceId = lead.LeadSourceID,
            LeadStatusId = lead.LeadStatusID,
            EstimatedValue = lead.EstimatedValue,
            AssignedTo = lead.AssignedTo
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static LeadFormViewModel ToFormViewModel(
            this LeadRequestDto request,
            int? leadId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = leadId,
            CustomerId = request.CustomerId,
            IdempotencyKey = idempotencyKey,
            LeadName = request.LeadName,
            Email = request.Email,
            Phone = request.Phone,
            LeadSourceId = request.LeadSourceId,
            LeadStatusId = request.LeadStatusId,
            EstimatedValue = request.EstimatedValue,
            AssignedTo = string.IsNullOrWhiteSpace(request.AssignedTo)
                ? null
                : request.AssignedTo.Trim()
        };

        /// <summary>Fills both dropdowns, marking the current choice.</summary>
        public static void ApplyOptions(
            this LeadFormViewModel form,
            LeadFormOptionsReadModel options)
        {
            form.StatusOptions = options.Statuses
                .Select(option => new SelectListItem(
                    option.Name,
                    option.Id.ToString(),
                    option.Id == form.LeadStatusId))
                .ToList();

            var sources = new List<SelectListItem>
            {
                new("(Unknown)", string.Empty, form.LeadSourceId is null)
            };

            sources.AddRange(options.Sources
                .Select(option => new SelectListItem(
                    option.Name,
                    option.Id.ToString(),
                    option.Id == form.LeadSourceId)));

            form.SourceOptions = sources;
        }

        public static void ApplyAssigneeOptions(
            this LeadFormViewModel form,
            AssigneeOptionsReadModel options)
        {
            form.AssigneeOptions = AssigneeOptionMappings.ToSelectList(options, form.AssignedTo);
        }
    }
}

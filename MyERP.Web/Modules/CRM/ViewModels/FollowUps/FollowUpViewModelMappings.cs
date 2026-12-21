using MyERP.Application.Dtos.FollowUps;
using MyERP.Application.ReadModels.Crm;
using MyERP.Application.ReadModels.FollowUps;
using MyERP.Web.Modules.CRM.ViewModels.Shared;

namespace MyERP.Web.Modules.CRM.ViewModels.FollowUps
{
    /// <summary>
    /// The only place that builds follow-up view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class FollowUpViewModelMappings
    {
        public static FollowUpListViewModel ToListViewModel(
            this FollowUpListReadModel list) => new()
        {
            Mine = list.Mine,
            Status = list.Status,
            Search = list.Search,
            PendingCount = list.PendingCount,
            OverdueCount = list.OverdueCount,
            CompletedCount = list.CompletedCount,
            TotalCount = list.TotalCount,
            Items = list.Items
                .Select(followUp => new FollowUpListItemViewModel
                {
                    FollowUpID = followUp.FollowUpID,
                    DueDate = followUp.DueDate,
                    Notes = followUp.Notes,
                    IsCompleted = followUp.IsCompleted,
                    CompletedAt = followUp.CompletedAt,
                    IsOverdue = followUp.IsOverdue,
                    OwnerName = followUp.OwnerName,
                    CustomerID = followUp.CustomerID,
                    CustomerName = followUp.CustomerName,
                    LeadID = followUp.LeadID,
                    LeadName = followUp.LeadName,
                    OpportunityID = followUp.OpportunityID,
                    OpportunityName = followUp.OpportunityName
                })
                .ToList()
        };

        /// <summary>The Edit page, pre-filled with the follow-up as it is stored.</summary>
        public static FollowUpFormViewModel ToFormViewModel(
            this FollowUpReadModel followUp) => new()
        {
            Id = followUp.FollowUpID,
            DueDate = followUp.DueDate,
            Notes = followUp.Notes,
            AssignedTo = followUp.AssignedTo,
            CustomerID = followUp.CustomerID,
            CustomerName = followUp.CustomerName,
            LeadID = followUp.LeadID,
            LeadName = followUp.LeadName,
            OpportunityID = followUp.OpportunityID,
            OpportunityName = followUp.OpportunityName
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static FollowUpFormViewModel ToFormViewModel(
            this FollowUpRequestDto request,
            int? followUpId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = followUpId,
            IdempotencyKey = idempotencyKey,
            DueDate = request.DueDate,
            Notes = request.Notes,
            CustomerID = request.CustomerId is > 0 ? request.CustomerId : null,
            LeadID = request.LeadId is > 0 ? request.LeadId : null,
            OpportunityID = request.OpportunityId is > 0 ? request.OpportunityId : null,
            AssignedTo = string.IsNullOrWhiteSpace(request.AssignedTo)
                ? null
                : request.AssignedTo.Trim()
        };

        public static void ApplyLinkOptions(
            this FollowUpFormViewModel form,
            CrmLinkOptionsReadModel options)
        {
            var (customers, leads, opportunities) = CrmLinkOptionMappings.ToSelectLists(
                options,
                form.CustomerID,
                form.LeadID,
                form.OpportunityID);

            form.CustomerOptions = customers;
            form.LeadOptions = leads;
            form.OpportunityOptions = opportunities;
        }

        public static void ApplyOptions(
            this FollowUpFormViewModel form,
            FollowUpFormOptionsReadModel options)
        {
            form.ApplyLinkOptions(options.Links);
        }

        public static void ApplyAssigneeOptions(
            this FollowUpFormViewModel form,
            AssigneeOptionsReadModel options)
        {
            form.AssigneeOptions = AssigneeOptionMappings.ToSelectList(options, form.AssignedTo);
        }
    }
}

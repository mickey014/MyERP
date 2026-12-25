using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Dtos.Activities;
using MyERP.Application.ReadModels.Activities;
using MyERP.Application.ReadModels.Crm;
using MyERP.Web.Modules.CRM.ViewModels.Shared;

namespace MyERP.Web.Modules.CRM.ViewModels.Activities
{
    /// <summary>
    /// The only place that builds activity view models, from application read
    /// models (when a page is first shown) or from a posted request DTO (when a
    /// form is shown again after an error).
    /// </summary>
    public static class ActivityViewModelMappings
    {
        public static ActivityListViewModel ToListViewModel(
            this ActivityListReadModel list) => new()
        {
            Mine = list.Mine,
            Search = list.Search,
            ActivityTypeId = list.ActivityTypeId,
            Status = list.Status,
            TypeOptions = list.Types
                .Select(type => new SelectListItem(
                    type.Name,
                    type.Id.ToString(),
                    type.Id == list.ActivityTypeId))
                .ToList(),
            Items = list.Items
                .Select(activity => new ActivityListItemViewModel
                {
                    ActivityID = activity.ActivityID,
                    Subject = activity.Subject,
                    TypeName = activity.TypeName,
                    ActivityDate = activity.ActivityDate,
                    IsCompleted = activity.IsCompleted,
                    OwnerName = activity.OwnerName,
                    CustomerID = activity.CustomerID,
                    CustomerName = activity.CustomerName,
                    LeadID = activity.LeadID,
                    LeadName = activity.LeadName,
                    OpportunityID = activity.OpportunityID,
                    OpportunityName = activity.OpportunityName
                })
                .ToList()
        };

        /// <summary>The Edit page, pre-filled with the activity as it is stored.</summary>
        public static ActivityFormViewModel ToFormViewModel(
            this ActivityReadModel activity) => new()
        {
            Id = activity.ActivityID,
            ActivityTypeId = activity.ActivityTypeID,
            Subject = activity.Subject,
            Description = activity.Description,
            ActivityDate = activity.ActivityDate,
            IsCompleted = activity.IsCompleted,
            CustomerID = activity.CustomerID,
            CustomerName = activity.CustomerName,
            LeadID = activity.LeadID,
            LeadName = activity.LeadName,
            OpportunityID = activity.OpportunityID,
            OpportunityName = activity.OpportunityName,
            AssignedTo = activity.AssignedTo
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static ActivityFormViewModel ToFormViewModel(
            this ActivityRequestDto request,
            long? activityId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = activityId,
            IdempotencyKey = idempotencyKey,
            ActivityTypeId = request.ActivityTypeId,
            Subject = request.Subject,
            Description = request.Description,
            ActivityDate = request.ActivityDate,
            IsCompleted = request.IsCompleted,
            CustomerID = request.CustomerId is > 0 ? request.CustomerId : null,
            LeadID = request.LeadId is > 0 ? request.LeadId : null,
            OpportunityID = request.OpportunityId is > 0 ? request.OpportunityId : null,
            AssignedTo = string.IsNullOrWhiteSpace(request.AssignedTo)
                ? null
                : request.AssignedTo.Trim()
        };

        /// <summary>Fills the type dropdown and all three link dropdowns.</summary>
        public static void ApplyOptions(
            this ActivityFormViewModel form,
            ActivityFormOptionsReadModel options)
        {
            form.TypeOptions = options.Types
                .Select(type => new SelectListItem(
                    type.Name,
                    type.Id.ToString(),
                    type.Id == form.ActivityTypeId))
                .ToList();

            form.ApplyLinkOptions(options.Links);
        }

        /// <summary>Fills only the type dropdown, for the Edit page where links are fixed.</summary>
        public static void ApplyTypeOptions(
            this ActivityFormViewModel form,
            ActivityFormOptionsReadModel options)
        {
            form.TypeOptions = options.Types
                .Select(type => new SelectListItem(
                    type.Name,
                    type.Id.ToString(),
                    type.Id == form.ActivityTypeId))
                .ToList();
        }

        public static void ApplyLinkOptions(
            this ActivityFormViewModel form,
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

        public static void ApplyAssigneeOptions(
            this ActivityFormViewModel form,
            AssigneeOptionsReadModel options)
        {
            form.AssigneeOptions = AssigneeOptionMappings.ToSelectList(options, form.AssignedTo);
        }
    }
}

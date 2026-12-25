using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;
using MyERP.Web.Modules.CRM.ViewModels.Shared;

namespace MyERP.Web.Modules.CRM.ViewModels.Activities
{
    /// <summary>The activities list: filters, the type dropdown, and the rows.</summary>
    public class ActivityListViewModel
    {
        public string PageTitle => "Activities";

        public string PageDescription =>
            "Calls, emails, meetings, and visits — what has been done, and what is still to do.";

        public string? Search { get; set; }

        public bool Mine { get; set; }

        public int? ActivityTypeId { get; set; }

        /// <summary>"open", "completed", or null for both.</summary>
        public string? Status { get; set; }

        public IReadOnlyList<SelectListItem> TypeOptions { get; set; } = [];

        public IReadOnlyList<ActivityListItemViewModel> Items { get; set; } = [];
    }

    /// <summary>One row in the activities table.</summary>
    public class ActivityListItemViewModel : CrmLinkedRowViewModel
    {
        public long ActivityID { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public DateTime ActivityDate { get; set; }
        public bool IsCompleted { get; set; }
        public string? OwnerName { get; set; }

        /// <summary>The state the row's check button asks for when clicked.</summary>
        public bool DesiredCompleted => !IsCompleted;
    }

    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends an ActivityRequestDto (Application layer), not this class.
    /// </summary>
    public class ActivityFormViewModel : CrmLinkedRowViewModel
    {
        /// <summary>Null when creating; the activity being edited otherwise.</summary>
        public long? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice logs only one activity.
        /// Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required(ErrorMessage = "Please select a type.")]
        [Display(Name = "Type")]
        public int? ActivityTypeId { get; set; }

        [Required(ErrorMessage = "Subject is required.")]
        [StringLength(Activity.SubjectMaxLength)]
        public string Subject { get; set; } = string.Empty;

        [StringLength(Activity.DescriptionMaxLength)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Date and time are required.")]
        [DataType(DataType.DateTime)]
        [SaneDate]
        [Display(Name = "Date & time")]
        public DateTime? ActivityDate { get; set; }

        [Display(Name = "Completed")]
        public bool IsCompleted { get; set; }

        [Display(Name = "Assigned to")]
        public string? AssignedTo { get; set; }

        public IReadOnlyList<SelectListItem> TypeOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> CustomerOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> LeadOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> OpportunityOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> AssigneeOptions { get; set; } = [];
    }
}

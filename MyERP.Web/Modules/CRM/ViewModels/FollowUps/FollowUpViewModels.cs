using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;
using MyERP.Web.Modules.CRM.ViewModels.Shared;

namespace MyERP.Web.Modules.CRM.ViewModels.FollowUps
{
    /// <summary>The follow-ups list: the status pills, their counts, and the rows.</summary>
    public class FollowUpListViewModel
    {
        public string PageTitle => "Follow-ups";

        public string PageDescription => "Reminders to reach back out — most urgent first.";

        /// <summary>"pending", "overdue", "completed", or "all".</summary>
        public string Status { get; set; } = "pending";

        public string? Search { get; set; }

        public bool Mine { get; set; }

        public int PendingCount { get; set; }
        public int OverdueCount { get; set; }
        public int CompletedCount { get; set; }
        public int TotalCount { get; set; }

        public IReadOnlyList<FollowUpListItemViewModel> Items { get; set; } = [];
    }

    /// <summary>One row in the follow-ups table.</summary>
    public class FollowUpListItemViewModel : CrmLinkedRowViewModel
    {
        public int FollowUpID { get; set; }
        public DateTime DueDate { get; set; }
        public string? Notes { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsOverdue { get; set; }
        public string? OwnerName { get; set; }

        /// <summary>The state the row's check button asks for when clicked.</summary>
        public bool DesiredCompleted => !IsCompleted;
    }

    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends a FollowUpRequestDto (Application layer), not this class.
    /// </summary>
    public class FollowUpFormViewModel : CrmLinkedRowViewModel
    {
        /// <summary>Null when creating; the follow-up being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice schedules only one
        /// follow-up. Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required(ErrorMessage = "A due date is required.")]
        [DataType(DataType.Date)]
        [SaneDate]
        [Display(Name = "Due date")]
        public DateTime? DueDate { get; set; }

        [StringLength(FollowUp.NotesMaxLength)]
        public string? Notes { get; set; }

        [Display(Name = "Assigned to")]
        public string? AssignedTo { get; set; }

        public IReadOnlyList<SelectListItem> CustomerOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> LeadOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> OpportunityOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> AssigneeOptions { get; set; } = [];
    }
}

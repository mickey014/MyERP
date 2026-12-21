using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Leads
{
    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends a LeadRequestDto (Application layer), not this class.
    /// </summary>
    public class LeadFormViewModel
    {
        /// <summary>Null when creating; the lead being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>Set when the lead is captured from a customer's profile page.</summary>
        public int? CustomerId { get; set; }

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice creates only one lead.
        /// Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required, StringLength(Lead.LeadNameMaxLength)]
        [Display(Name = "Lead name")]
        public string LeadName { get; set; } = string.Empty;

        [StringLength(Lead.EmailMaxLength)]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string? Email { get; set; }

        [StringLength(Lead.PhoneMaxLength)]
        [ContactPhone]
        public string? Phone { get; set; }

        [Display(Name = "Source")]
        public int? LeadSourceId { get; set; }

        [Required(ErrorMessage = "Please select a status.")]
        [Display(Name = "Status")]
        public int? LeadStatusId { get; set; }

        [Range(0, 999999999, ErrorMessage = "Estimated value must be between zero and 999,999,999.")]
        [MaxDecimalPlaces(2)]
        [Display(Name = "Estimated value")]
        public decimal? EstimatedValue { get; set; }

        [Display(Name = "Assigned to")]
        public string? AssignedTo { get; set; }

        public IReadOnlyList<SelectListItem> StatusOptions { get; set; } = [];

        public IReadOnlyList<SelectListItem> SourceOptions { get; set; } = [];

        public IReadOnlyList<SelectListItem> AssigneeOptions { get; set; } = [];
    }
}

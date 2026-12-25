using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Opportunities
{
    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends an OpportunityRequestDto (Application layer), not this class.
    /// </summary>
    public class OpportunityFormViewModel
    {
        /// <summary>Null when creating; the deal being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice creates only one deal.
        /// Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required(ErrorMessage = "Please select a customer.")]
        [Display(Name = "Customer")]
        public int? CustomerId { get; set; }

        [Required(ErrorMessage = "Opportunity name is required.")]
        [StringLength(Opportunity.NameMaxLength)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a stage.")]
        [Display(Name = "Stage")]
        public int? OpportunityStageId { get; set; }

        [Required(ErrorMessage = "Estimated value is required.")]
        [Range(0, 999999999, ErrorMessage = "Estimated value must be between zero and 999,999,999.")]
        [MaxDecimalPlaces(2)]
        [Display(Name = "Estimated value")]
        public decimal? EstimatedValue { get; set; }

        [DataType(DataType.Date)]
        [SaneDate]
        [Display(Name = "Expected close date")]
        public DateTime? ExpectedCloseDate { get; set; }

        [StringLength(Opportunity.DescriptionMaxLength)]
        public string? Description { get; set; }

        [Display(Name = "Assigned to")]
        public string? AssignedTo { get; set; }

        public List<SelectListItem> CustomerOptions { get; set; } = [];
        public List<SelectListItem> StageOptions { get; set; } = [];
        public IReadOnlyList<SelectListItem> AssigneeOptions { get; set; } = [];
    }
}

using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Activities;

/// <summary>
/// Write side: the data a caller sends to log or change an activity. It is the
/// payload of <c>CreateActivityCommand</c> and <c>UpdateActivityCommand</c>;
/// which activity is being changed travels separately, as the command's id.
/// </summary>
public class ActivityRequestDto
{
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

    // Only read when the activity is created; links are fixed afterwards.
    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }

    [Display(Name = "Lead")]
    public int? LeadId { get; set; }

    [Display(Name = "Opportunity")]
    public int? OpportunityId { get; set; }

    /// <summary>ApplicationUser.Id of the owner; blank means Unassigned.</summary>
    public string? AssignedTo { get; set; }
}

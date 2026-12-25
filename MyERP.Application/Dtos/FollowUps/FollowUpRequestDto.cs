using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.FollowUps;

/// <summary>
/// Write side: the data a caller sends to schedule or change a follow-up. It is
/// the payload of <c>CreateFollowUpCommand</c> and <c>UpdateFollowUpCommand</c>;
/// which follow-up is being changed travels separately, as the command's id.
/// </summary>
public class FollowUpRequestDto
{
    [Required(ErrorMessage = "A due date is required.")]
    [DataType(DataType.Date)]
    [SaneDate]
    [Display(Name = "Due date")]
    public DateTime? DueDate { get; set; }

    [StringLength(FollowUp.NotesMaxLength)]
    public string? Notes { get; set; }

    // Only read when the follow-up is created; links are fixed afterwards.
    [Display(Name = "Customer")]
    public int? CustomerId { get; set; }

    [Display(Name = "Lead")]
    public int? LeadId { get; set; }

    [Display(Name = "Opportunity")]
    public int? OpportunityId { get; set; }

    /// <summary>ApplicationUser.Id of the owner; blank means Unassigned.</summary>
    public string? AssignedTo { get; set; }
}

using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Leads;

/// <summary>
/// Write side: the data a caller sends to create or change a lead. It is the
/// payload of <c>CreateLeadCommand</c> and <c>UpdateLeadCommand</c>; which lead
/// is being changed travels separately, as the command's id.
/// </summary>
public class LeadRequestDto
{
    /// <summary>Set when the lead is captured from a customer's profile page.</summary>
    public int? CustomerId { get; set; }

    [Required, StringLength(Lead.LeadNameMaxLength)]
    public string LeadName { get; set; } = string.Empty;

    [StringLength(Lead.EmailMaxLength)]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string? Email { get; set; }

    [StringLength(Lead.PhoneMaxLength)]
    [ContactPhone]
    public string? Phone { get; set; }

    /// <summary>Null means "(Unknown)".</summary>
    public int? LeadSourceId { get; set; }

    [Required(ErrorMessage = "Please select a status.")]
    public int? LeadStatusId { get; set; }

    [Range(0, 999999999, ErrorMessage = "Estimated value must be between zero and 999,999,999.")]
    [MaxDecimalPlaces(2)]
    public decimal? EstimatedValue { get; set; }

    /// <summary>ApplicationUser.Id of the owner; blank means Unassigned.</summary>
    public string? AssignedTo { get; set; }
}

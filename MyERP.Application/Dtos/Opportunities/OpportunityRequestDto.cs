using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Opportunities;

/// <summary>
/// Write side: the data a caller sends to create or change an opportunity. It
/// is the payload of <c>CreateOpportunityCommand</c> and
/// <c>UpdateOpportunityCommand</c>; which deal is being changed travels
/// separately, as the command's id.
/// </summary>
public class OpportunityRequestDto
{
    [Required(ErrorMessage = "Please select a customer.")]
    public int? CustomerId { get; set; }

    [Required(ErrorMessage = "Opportunity name is required.")]
    [StringLength(Opportunity.NameMaxLength)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a stage.")]
    public int? OpportunityStageId { get; set; }

    [Required(ErrorMessage = "Estimated value is required.")]
    [Range(0, 999999999, ErrorMessage = "Estimated value must be between zero and 999,999,999.")]
    [MaxDecimalPlaces(2)]
    public decimal? EstimatedValue { get; set; }

    [DataType(DataType.Date)]
    [SaneDate]
    public DateTime? ExpectedCloseDate { get; set; }

    [StringLength(Opportunity.DescriptionMaxLength)]
    public string? Description { get; set; }

    /// <summary>ApplicationUser.Id of the owner; blank means Unassigned.</summary>
    public string? AssignedTo { get; set; }
}

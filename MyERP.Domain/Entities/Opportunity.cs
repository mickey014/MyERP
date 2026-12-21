using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    /// <summary>
    /// A qualified deal on the CRM pipeline. Unlike a lead, an opportunity is
    /// always tied to a known customer and sits in one stage of the board.
    /// </summary>
    public class Opportunity
    {
        public const int NameMaxLength = 200;
        public const int DescriptionMaxLength = 1000;
        public const int AssignedToMaxLength = 450;

        /// <summary>Keeps an estimated value inside the decimal(18,2) range.</summary>
        public const decimal MaxEstimatedValue = 999_999_999m;

        private Opportunity()
        {
        }

        public int OpportunityID { get; private set; }

        /// <summary>
        /// Required: an opportunity represents a qualified deal already tied
        /// to a known customer record.
        /// </summary>
        public int CustomerID { get; private set; }
        public Customer Customer { get; private set; } = null!;

        public string Name { get; private set; } = string.Empty;

        public int OpportunityStageID { get; private set; }
        public OpportunityStage OpportunityStage { get; private set; } = null!;

        public decimal EstimatedValue { get; private set; }

        public DateTime? ExpectedCloseDate { get; private set; }

        /// <summary>ApplicationUser.Id of the salesperson this opportunity is assigned to.</summary>
        public string? AssignedTo { get; private set; }

        public string? Description { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public ICollection<Activity> Activities { get; set; } = new List<Activity>();
        public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();

        /// <summary>Captures a new deal for a customer.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static Opportunity Create(
            int customerId,
            string name,
            int opportunityStageId,
            decimal estimatedValue,
            DateTime? expectedCloseDate = null,
            string? description = null,
            string? assignedTo = null)
        {
            EnsureCustomer(customerId);
            EnsureStage(opportunityStageId);

            var opportunity = new Opportunity
            {
                CustomerID = customerId,
                OpportunityStageID = opportunityStageId,
                CreatedAt = DateTime.UtcNow,
                AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim()
            };

            opportunity.SetDetails(name, estimatedValue, expectedCloseDate, description);

            return opportunity;
        }

        /// <summary>Changes the editable deal fields, enforcing the same rules as Create.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(
            int customerId,
            string name,
            int opportunityStageId,
            decimal estimatedValue,
            DateTime? expectedCloseDate,
            string? description,
            string? assignedTo)
        {
            EnsureCustomer(customerId);
            EnsureStage(opportunityStageId);

            SetDetails(name, estimatedValue, expectedCloseDate, description);

            CustomerID = customerId;
            OpportunityStageID = opportunityStageId;
            AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim();
        }

        /// <summary>Moves the deal to another stage on the board.</summary>
        /// <exception cref="DomainException">The stage id is not usable.</exception>
        public void MoveToStage(int opportunityStageId)
        {
            EnsureStage(opportunityStageId);

            OpportunityStageID = opportunityStageId;
        }

        private static void EnsureCustomer(int customerId)
        {
            if (customerId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a customer.");
            }
        }

        private static void EnsureStage(int opportunityStageId)
        {
            if (opportunityStageId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a stage.");
            }
        }

        private void SetDetails(
            string name,
            decimal estimatedValue,
            DateTime? expectedCloseDate,
            string? description)
        {
            name = (name ?? string.Empty).Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (name.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Opportunity name is required.");
            }

            if (name.Length > NameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Opportunity name cannot be longer than {NameMaxLength} characters.");
            }

            if (estimatedValue < 0m || estimatedValue > MaxEstimatedValue)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Estimated value must be between zero and 999,999,999.");
            }

            if (!ValidationLimits.HasAtMostDecimalPlaces(estimatedValue, 2))
            {
                throw new DomainException(ErrorKind.Validation, "Use at most 2 decimal places.");
            }

            if (expectedCloseDate.HasValue && !ValidationLimits.IsSaneDate(expectedCloseDate.Value))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Enter a date between the years 2000 and 2100.");
            }

            if (description is { Length: > DescriptionMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Description cannot be longer than {DescriptionMaxLength} characters.");
            }

            Name = name;
            EstimatedValue = estimatedValue;
            ExpectedCloseDate = expectedCloseDate;
            Description = description;
        }
    }
}

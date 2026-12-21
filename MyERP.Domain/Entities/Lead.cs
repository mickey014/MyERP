using System.Net.Mail;
using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    /// <summary>
    /// A prospect on the CRM pipeline. A lead can exist before any Customer
    /// record does and only gets linked to one when it is converted.
    /// </summary>
    public class Lead
    {
        public const int LeadNameMaxLength = 150;
        public const int EmailMaxLength = 256;
        public const int PhoneMaxLength = 30;
        public const int AssignedToMaxLength = 450;

        /// <summary>Keeps an estimated value inside the decimal(18,2) range.</summary>
        public const decimal MaxEstimatedValue = 999_999_999m;

        private Lead()
        {
        }

        public int LeadID { get; private set; }

        /// <summary>
        /// Nullable: a lead commonly arrives before any Customer record
        /// exists and only gets linked once qualified/converted.
        /// </summary>
        public int? CustomerID { get; private set; }
        public Customer? Customer { get; private set; }

        public string LeadName { get; private set; } = string.Empty;

        public string? Email { get; private set; }

        public string? Phone { get; private set; }

        public int? LeadSourceID { get; private set; }
        public LeadSource? LeadSource { get; private set; }

        public int LeadStatusID { get; private set; }
        public LeadStatus LeadStatus { get; private set; } = null!;

        /// <summary>ApplicationUser.Id of the salesperson this lead is assigned to.</summary>
        public string? AssignedTo { get; private set; }

        public decimal? EstimatedValue { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public ICollection<Activity> Activities { get; set; } = new List<Activity>();
        public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();

        /// <summary>Captures a new prospect.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static Lead Create(
            string leadName,
            int leadStatusId,
            int? leadSourceId = null,
            string? email = null,
            string? phone = null,
            decimal? estimatedValue = null,
            int? customerId = null,
            string? assignedTo = null)
        {
            EnsureStatus(leadStatusId);

            var lead = new Lead
            {
                LeadStatusID = leadStatusId,
                LeadSourceID = leadSourceId,
                CustomerID = customerId,
                AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            lead.SetDetails(leadName, email, phone, estimatedValue);

            return lead;
        }

        /// <summary>
        /// Changes the editable lead fields, enforcing the same rules as Create.
        /// The customer link is not editable here — it is set by conversion.
        /// </summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(
            string leadName,
            int leadStatusId,
            int? leadSourceId,
            string? email,
            string? phone,
            decimal? estimatedValue,
            string? assignedTo)
        {
            EnsureStatus(leadStatusId);

            SetDetails(leadName, email, phone, estimatedValue);

            LeadStatusID = leadStatusId;
            LeadSourceID = leadSourceId;
            AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim();
        }

        /// <summary>
        /// Points the lead at a customer. The foreign key is completed by EF on
        /// save when the customer is still new, so both rows commit together.
        /// </summary>
        public void LinkTo(Customer customer)
        {
            ArgumentNullException.ThrowIfNull(customer);

            Customer = customer;
        }

        /// <summary>Moves the lead into the pipeline's converted status.</summary>
        /// <exception cref="DomainException">The converted status id is not usable.</exception>
        public void MarkConverted(int convertedStatusId)
        {
            EnsureStatus(convertedStatusId);

            LeadStatusID = convertedStatusId;
        }

        /// <summary>
        /// Leads carry one name; Customers need a first and a last. Splits on the
        /// last space ("Maria Clara Santos" -> "Maria Clara" / "Santos"). A
        /// one-word name leaves the last name empty for a human to fill in.
        /// </summary>
        public (string FirstName, string LastName) SplitCustomerName()
        {
            var name = LeadName.Trim();
            var lastSpace = name.LastIndexOf(' ');

            if (lastSpace < 0)
            {
                return (name, string.Empty);
            }

            return (name[..lastSpace].Trim(), name[(lastSpace + 1)..].Trim());
        }

        private static void EnsureStatus(int leadStatusId)
        {
            if (leadStatusId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a status.");
            }
        }

        private void SetDetails(
            string leadName,
            string? email,
            string? phone,
            decimal? estimatedValue)
        {
            leadName = (leadName ?? string.Empty).Trim();
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

            if (leadName.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Lead name is required.");
            }

            if (leadName.Length > LeadNameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Lead name cannot be longer than {LeadNameMaxLength} characters.");
            }

            if (email is { Length: > EmailMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Email cannot be longer than {EmailMaxLength} characters.");
            }

            if (email is not null && !MailAddress.TryCreate(email, out _))
            {
                throw new DomainException(ErrorKind.Validation, "Enter a valid email address.");
            }

            if (phone is { Length: > PhoneMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Phone cannot be longer than {PhoneMaxLength} characters.");
            }

            if (!ValidationLimits.IsValidContactPhone(phone))
            {
                throw new DomainException(ErrorKind.Validation, ValidationLimits.ContactPhoneMessage);
            }

            if (estimatedValue is < 0m or > MaxEstimatedValue)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Estimated value must be between zero and 999,999,999.");
            }

            if (estimatedValue is not null && !ValidationLimits.HasAtMostDecimalPlaces(estimatedValue.Value, 2))
            {
                throw new DomainException(ErrorKind.Validation, "Use at most 2 decimal places.");
            }

            LeadName = leadName;
            Email = email;
            Phone = phone;
            EstimatedValue = estimatedValue;
        }
    }
}

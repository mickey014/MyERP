using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    /// <summary>
    /// A logged call/email/meeting/etc., optionally tied to a Customer, a Lead,
    /// and/or an Opportunity. What it is linked to is fixed once it is logged.
    /// </summary>
    public class Activity
    {
        public const int SubjectMaxLength = 200;
        public const int DescriptionMaxLength = 1000;
        public const int AssignedToMaxLength = 450;

        private Activity()
        {
        }

        public long ActivityID { get; private set; }

        public int? CustomerID { get; private set; }
        public Customer? Customer { get; private set; }

        public int? LeadID { get; private set; }
        public Lead? Lead { get; private set; }

        public int? OpportunityID { get; private set; }
        public Opportunity? Opportunity { get; private set; }

        public int ActivityTypeID { get; private set; }
        public ActivityType ActivityType { get; private set; } = null!;

        public string Subject { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public DateTime ActivityDate { get; private set; }

        /// <summary>ApplicationUser.Id of whoever owns this activity.</summary>
        public string? AssignedTo { get; private set; }

        public bool IsCompleted { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Logs a new activity against whichever CRM record it belongs to.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static Activity Create(
            int activityTypeId,
            string subject,
            string? description,
            DateTime activityDate,
            int? customerId = null,
            int? leadId = null,
            int? opportunityId = null,
            bool isCompleted = false,
            string? assignedTo = null)
        {
            EnsureType(activityTypeId);

            var activity = new Activity
            {
                ActivityTypeID = activityTypeId,
                CustomerID = NormalizeId(customerId),
                LeadID = NormalizeId(leadId),
                OpportunityID = NormalizeId(opportunityId),
                IsCompleted = isCompleted,
                AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            activity.SetDetails(subject, description, activityDate);

            return activity;
        }

        /// <summary>
        /// Changes the editable fields, enforcing the same rules as Create.
        /// The customer/lead/opportunity links are not editable here — they are
        /// fixed when the activity is logged.
        /// </summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(
            int activityTypeId,
            string subject,
            string? description,
            DateTime activityDate,
            bool isCompleted,
            string? assignedTo)
        {
            EnsureType(activityTypeId);

            SetDetails(subject, description, activityDate);

            ActivityTypeID = activityTypeId;
            IsCompleted = isCompleted;
            AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim();
        }

        /// <summary>Marks a planned activity as done. Calling it twice is harmless.</summary>
        public void Complete()
        {
            IsCompleted = true;
        }

        /// <summary>Puts a completed activity back on the open list.</summary>
        public void Reopen()
        {
            IsCompleted = false;
        }

        private static void EnsureType(int activityTypeId)
        {
            if (activityTypeId <= 0)
            {
                throw new DomainException(ErrorKind.Validation, "Please select a type.");
            }
        }

        /// <summary>
        /// The form's empty choice posts 0; the database stores "no link" as null.
        /// </summary>
        private static int? NormalizeId(int? id) => id is > 0 ? id : null;

        private void SetDetails(string subject, string? description, DateTime activityDate)
        {
            subject = (subject ?? string.Empty).Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (subject.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Subject is required.");
            }

            if (subject.Length > SubjectMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Subject cannot be longer than {SubjectMaxLength} characters.");
            }

            if (description is { Length: > DescriptionMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Details cannot be longer than {DescriptionMaxLength} characters.");
            }

            if (activityDate == default)
            {
                throw new DomainException(ErrorKind.Validation, "Date and time are required.");
            }

            if (!ValidationLimits.IsSaneDate(activityDate))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Enter a date between the years 2000 and 2100.");
            }

            Subject = subject;
            Description = description;
            ActivityDate = activityDate;
        }
    }
}

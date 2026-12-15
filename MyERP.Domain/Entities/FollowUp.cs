using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    /// <summary>
    /// A scheduled follow-up reminder, optionally tied to a Customer, a Lead,
    /// and/or an Opportunity. What it is linked to is fixed once scheduled.
    /// </summary>
    public class FollowUp
    {
        public const int NotesMaxLength = 1000;
        public const int AssignedToMaxLength = 450;

        private FollowUp()
        {
        }

        public int FollowUpID { get; private set; }

        public int? CustomerID { get; private set; }
        public Customer? Customer { get; private set; }

        public int? LeadID { get; private set; }
        public Lead? Lead { get; private set; }

        public int? OpportunityID { get; private set; }
        public Opportunity? Opportunity { get; private set; }

        public DateTime DueDate { get; private set; }

        public string? Notes { get; private set; }

        /// <summary>ApplicationUser.Id of whoever owns this follow-up.</summary>
        public string? AssignedTo { get; private set; }

        public bool IsCompleted { get; private set; }

        public DateTime? CompletedAt { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Schedules a reminder against whichever CRM record it belongs to.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static FollowUp Create(
            DateTime dueDate,
            string? notes = null,
            int? customerId = null,
            int? leadId = null,
            int? opportunityId = null,
            string? assignedTo = null)
        {
            var followUp = new FollowUp
            {
                CustomerID = NormalizeId(customerId),
                LeadID = NormalizeId(leadId),
                OpportunityID = NormalizeId(opportunityId),
                AssignedTo = string.IsNullOrWhiteSpace(assignedTo) ? null : assignedTo.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            followUp.SetDetails(dueDate, notes);

            return followUp;
        }

        /// <summary>
        /// Changes the editable fields, enforcing the same rules as Create.
        /// The customer/lead/opportunity links stay fixed.
        /// </summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(DateTime dueDate, string? notes)
        {
            SetDetails(dueDate, notes);
        }

        /// <summary>
        /// Marks the reminder done and stamps when. Completing an already
        /// completed follow-up keeps the original timestamp, so a replay of
        /// the same request cannot move it.
        /// </summary>
        public void Complete(DateTime completedAtUtc)
        {
            if (IsCompleted)
            {
                return;
            }

            IsCompleted = true;
            CompletedAt = completedAtUtc;
        }

        /// <summary>Reopens a completed reminder and clears its completion stamp.</summary>
        public void Reopen()
        {
            IsCompleted = false;
            CompletedAt = null;
        }

        /// <summary>
        /// The form's empty choice posts 0; the database stores "no link" as null.
        /// </summary>
        private static int? NormalizeId(int? id) => id is > 0 ? id : null;

        private void SetDetails(DateTime dueDate, string? notes)
        {
            notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

            if (dueDate == default)
            {
                throw new DomainException(ErrorKind.Validation, "A due date is required.");
            }

            if (notes is { Length: > NotesMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Notes cannot be longer than {NotesMaxLength} characters.");
            }

            // A follow-up is due on a day, not at a time.
            DueDate = dueDate.Date;
            Notes = notes;
        }
    }
}

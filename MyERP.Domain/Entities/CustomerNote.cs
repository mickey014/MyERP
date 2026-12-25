using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class CustomerNote
    {
        public const int NoteMaxLength = 2000;

        public int CustomerNoteID { get; set; }

        public int CustomerID { get; set; }
        public Customer Customer { get; set; } = null!;

        public string Note { get; set; } = string.Empty;

        /// <summary>
        /// ApplicationUser.Id of the author. Stored as a plain string
        /// rather than a navigation-backed foreign key — see the
        /// "Identity references" note in ApplicationDbContext.
        /// </summary>
        public string? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Creates a note, enforcing the profile's note rules.</summary>
        /// <exception cref="DomainException">The note is empty or too long.</exception>
        public static CustomerNote Create(int customerId, string note, string? createdBy = null)
        {
            note = (note ?? string.Empty).Trim();

            if (note.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Write something before saving a note.");
            }

            if (note.Length > NoteMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"A note cannot be longer than {NoteMaxLength} characters.");
            }

            return new CustomerNote
            {
                CustomerID = customerId,
                Note = note,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow
            };
        }
    }
}

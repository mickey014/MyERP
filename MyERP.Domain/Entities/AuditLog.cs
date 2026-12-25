namespace MyERP.Domain.Entities
{
    /// <summary>
    /// One append-only audit entry. Nothing in the application updates or
    /// deletes these rows; they are written by the audit trail and the
    /// SaveChanges interceptor.
    /// </summary>
    public class AuditLog
    {
        public const int ActionMaxLength = 100;
        public const int EntityNameMaxLength = 100;
        public const int EntityIdMaxLength = 64;
        public const int UserIdMaxLength = 450; // matches Identity's key length
        public const int UserNameMaxLength = 256;

        private AuditLog()
        {
        }

        public long AuditLogID { get; private set; }

        /// <summary>ApplicationUser.Id of the actor; null for the system or an unknown sign-in attempt.</summary>
        public string? UserID { get; private set; }

        /// <summary>The actor's sign-in name at the time, kept so the log still reads well after a rename.</summary>
        public string? UserName { get; private set; }

        public string Action { get; private set; } = string.Empty;

        public string EntityName { get; private set; } = string.Empty;

        public string? EntityID { get; private set; }

        /// <summary>JSON of the values before the change (updates and deletes only).</summary>
        public string? OldValues { get; private set; }

        /// <summary>JSON of the values after the change (creates and updates only).</summary>
        public string? NewValues { get; private set; }

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public static AuditLog Record(
            string? userId,
            string? userName,
            string action,
            string entityName,
            string? entityId,
            string? oldValues,
            string? newValues,
            DateTime? createdAt = null)
        {
            return new AuditLog
            {
                UserID = userId,
                UserName = userName,
                Action = action.Trim(),
                EntityName = entityName.Trim(),
                EntityID = entityId,
                OldValues = oldValues,
                NewValues = newValues,
                CreatedAt = createdAt ?? DateTime.UtcNow
            };
        }
    }
}

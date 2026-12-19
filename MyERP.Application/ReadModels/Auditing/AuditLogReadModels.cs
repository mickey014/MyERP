namespace MyERP.Application.ReadModels.Auditing
{
    /// <summary>One page of the Admin Audit log, with its field-level changes already flattened.</summary>
    public sealed class AuditLogPageReadModel
    {
        public IReadOnlyList<AuditLogEntryReadModel> Items { get; set; } = [];

        public IReadOnlyList<string> EntityNames { get; set; } = [];

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 50;

        public int TotalCount { get; set; }

        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    }

    public sealed class AuditLogEntryReadModel
    {
        public long AuditLogID { get; set; }

        /// <summary>Stored as UTC; the presentation layer converts it for display.</summary>
        public DateTime CreatedAt { get; set; }

        public string? UserName { get; set; }

        public string Action { get; set; } = string.Empty;

        public string EntityName { get; set; } = string.Empty;

        public string? EntityID { get; set; }

        public IReadOnlyList<AuditFieldChangeReadModel> Changes { get; set; } = [];
    }

    /// <summary>One field's before/after. Old is null for a create, New for a delete.</summary>
    public sealed class AuditFieldChangeReadModel
    {
        public string Field { get; set; } = string.Empty;

        public string? Old { get; set; }

        public string? New { get; set; }
    }
}

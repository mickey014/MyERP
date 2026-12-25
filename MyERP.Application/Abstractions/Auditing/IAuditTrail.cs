namespace MyERP.Application.Abstractions.Auditing
{
    /// <summary>
    /// Records an audit event that EF change tracking cannot see (a sign-in,
    /// a user-management action...). Implementations never throw: a failure
    /// to audit is logged, not allowed to break the operation being audited.
    /// </summary>
    public interface IAuditTrail
    {
        /// <summary>
        /// <paramref name="userId"/> / <paramref name="userName"/> default to the
        /// signed-in user; pass them only when nobody is signed in yet.
        /// </summary>
        Task LogAsync(
            string action,
            string entityName,
            string? entityId,
            object? oldValues = null,
            object? newValues = null,
            string? userId = null,
            string? userName = null,
            CancellationToken cancellationToken = default);
    }
}

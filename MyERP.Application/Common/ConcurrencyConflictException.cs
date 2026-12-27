namespace MyERP.Application.Common;

/// <summary>
/// Raised by the persistence layer when a save loses an optimistic-concurrency
/// check (for example two checkouts racing for the same stock row). The
/// handler decides whether to retry from fresh data or report a conflict.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException()
        : base("The data changed while it was being saved.")
    {
    }

    public ConcurrencyConflictException(Exception innerException)
        : base("The data changed while it was being saved.", innerException)
    {
    }
}

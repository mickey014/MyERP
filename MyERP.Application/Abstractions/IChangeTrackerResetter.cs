namespace MyERP.Application.Abstractions
{
    /// <summary>
    /// Drops the current unit of work's tracked changes after a concurrency
    /// conflict so a retried command reloads fresh data. Staged idempotency
    /// records stay in place because they belong to the whole request.
    /// </summary>
    public interface IChangeTrackerResetter
    {
        void ResetForRetry();
    }
}

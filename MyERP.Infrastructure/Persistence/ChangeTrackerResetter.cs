using Microsoft.EntityFrameworkCore;
using MyERP.Application.Abstractions;

namespace MyERP.Infrastructure.Persistence
{
    /// <summary>
    /// Clears the request's DbContext change tracker so the next retry reads
    /// current rows. Idempotency records are added by the pipeline behavior
    /// before the handler runs, so they must survive the reset and still commit
    /// with the successful attempt.
    /// </summary>
    public sealed class ChangeTrackerResetter(ApplicationDbContext db) : IChangeTrackerResetter
    {
        public void ResetForRetry()
        {
            var stagedKeys = db.ChangeTracker.Entries<IdempotencyRecord>()
                .Where(entry => entry.State == EntityState.Added)
                .Select(entry => entry.Entity)
                .ToList();

            db.ChangeTracker.Clear();

            foreach (var record in stagedKeys)
            {
                db.IdempotencyRecords.Add(record);
            }
        }
    }
}

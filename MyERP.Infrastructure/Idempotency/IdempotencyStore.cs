using Microsoft.EntityFrameworkCore;
using MyERP.Application.Abstractions;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Idempotency
{
    /// <summary>
    /// Uses the request's own ApplicationDbContext (it is scoped), so a key staged
    /// here is saved by the same SaveChanges as the repositories' changes.
    /// </summary>
    public class IdempotencyStore : IIdempotencyStore
    {
        private readonly ApplicationDbContext db;

        public IdempotencyStore(ApplicationDbContext db)
        {
            this.db = db;
        }

        public async Task<string?> FindRequestHashAsync(
            Guid key,
            string scope,
            CancellationToken cancellationToken)
        {
            // AsNoTracking: must see what is COMMITTED, never a record staged by this request.
            return await db.IdempotencyRecords
                .AsNoTracking()
                .Where(r => r.IdempotencyKey == key && r.Scope == scope)
                .Select(r => r.RequestHash)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public void Register(Guid key, string scope, string requestHash)
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord
            {
                IdempotencyKey = key,
                Scope = scope,
                RequestHash = requestHash,
                CreatedAtUtc = DateTime.UtcNow
            });
        }

        public void Discard(Guid key, string scope)
        {
            var staged = db.ChangeTracker.Entries<IdempotencyRecord>().FirstOrDefault(e =>
                e.State == EntityState.Added &&
                e.Entity.IdempotencyKey == key &&
                e.Entity.Scope == scope);

            if (staged is not null)
            {
                staged.State = EntityState.Detached;
            }
        }
    }
}

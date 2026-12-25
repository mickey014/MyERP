using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;

namespace MyERP.Infrastructure.Persistence.Auditing
{
    /// <summary>
    /// The single place audit rows are written. An audit failure is logged and
    /// swallowed, and failed entries are detached, so it never breaks the
    /// operation being audited or lingers for the next save.
    /// </summary>
    public sealed class AuditLogWriter(
        ApplicationDbContext db,
        ILogger<AuditLogWriter> logger)
    {
        public async Task WriteAsync(AuditLog entry, CancellationToken cancellationToken = default)
        {
            try
            {
                db.AuditLogs.Add(entry);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                db.Entry(entry).State = EntityState.Detached;
                logger.LogError(exception, "Could not write audit entry \"{Action}\".", entry.Action);
            }
        }

        public async Task WriteManyAsync(
            IReadOnlyList<AuditLog> entries,
            CancellationToken cancellationToken = default)
        {
            if (entries.Count == 0)
            {
                return;
            }

            try
            {
                db.AuditLogs.AddRange(entries);
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception exception)
            {
                foreach (var entry in entries)
                {
                    db.Entry(entry).State = EntityState.Detached;
                }

                logger.LogError(exception, "Could not write {Count} audit entries.", entries.Count);
            }
        }

        public void WriteMany(IReadOnlyList<AuditLog> entries)
        {
            if (entries.Count == 0)
            {
                return;
            }

            try
            {
                db.AuditLogs.AddRange(entries);
                db.SaveChanges();
            }
            catch (Exception exception)
            {
                foreach (var entry in entries)
                {
                    db.Entry(entry).State = EntityState.Detached;
                }

                logger.LogError(exception, "Could not write {Count} audit entries.", entries.Count);
            }
        }
    }
}

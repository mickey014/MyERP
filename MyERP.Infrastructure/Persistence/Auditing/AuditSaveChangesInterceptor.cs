using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;

namespace MyERP.Infrastructure.Persistence.Auditing
{
    /// <summary>
    /// Records every create / update / delete of the business records listed
    /// in <see cref="AuditedTypes"/>, with before-and-after values and who did
    /// it. It hooks SaveChanges so every code path is covered.
    ///
    /// Deliberately NOT audited here: users and roles (they hold password
    /// hashes and security stamps; user management is logged explicitly with
    /// safe values), line items, payments, inventory rows and the inventory
    /// ledger — they are details of a Sale / Return / stock change that is
    /// itself recorded, or its own ledger.
    ///
    /// Audit rows are written in a separate scope after the business save, so
    /// an audit failure never rolls back or fails the operation.
    /// </summary>
    public sealed class AuditSaveChangesInterceptor(
        IServiceScopeFactory scopeFactory,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditSaveChangesInterceptor> logger) : SaveChangesInterceptor
    {
        private static readonly HashSet<Type> AuditedTypes =
        [
            typeof(Category), typeof(Product),
            typeof(Customer), typeof(CustomerNote),
            typeof(Lead), typeof(Opportunity), typeof(Activity), typeof(FollowUp),
            typeof(Sale), typeof(SaleReturn)
        ];

        // Changing only these isn't worth a row of its own.
        private static readonly HashSet<string> IgnoredProperties = ["UpdatedAt"];

        private readonly List<PendingAudit> pending = [];

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Collect(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
        {
            Collect(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        public override async ValueTask<int> SavedChangesAsync(
            SaveChangesCompletedEventData eventData,
            int result,
            CancellationToken cancellationToken = default)
        {
            var rows = Materialize();
            var saved = await base.SavedChangesAsync(eventData, result, cancellationToken);
            await WriteBestEffortAsync(rows, cancellationToken);
            return saved;
        }

        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            var rows = Materialize();
            var saved = base.SavedChanges(eventData, result);

            if (rows.Count > 0)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    scope.ServiceProvider.GetRequiredService<AuditLogWriter>().WriteMany(rows);
                }
                catch (Exception exception)
                {
                    logger.LogError(exception, "Could not write {Count} audit entries.", rows.Count);
                }
            }

            return saved;
        }

        public override Task SaveChangesFailedAsync(
            DbContextErrorEventData eventData,
            CancellationToken cancellationToken = default)
        {
            pending.Clear(); // nothing was saved, so there's nothing to record
            return base.SaveChangesFailedAsync(eventData, cancellationToken);
        }

        public override void SaveChangesFailed(DbContextErrorEventData eventData)
        {
            pending.Clear();
            base.SaveChangesFailed(eventData);
        }

        private void Collect(DbContext? context)
        {
            pending.Clear();
            if (context is null)
            {
                return;
            }

            context.ChangeTracker.DetectChanges();

            foreach (var entry in context.ChangeTracker.Entries().ToList())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                {
                    continue;
                }

                var clrType = entry.Metadata.ClrType;
                if (!AuditedTypes.Contains(clrType))
                {
                    continue;
                }

                var name = clrType.Name;

                if (entry.State == EntityState.Added)
                {
                    // The key (and final values) don't exist until the row is
                    // saved, so these are filled in afterwards, in Materialize.
                    pending.Add(new PendingAudit
                    {
                        State = EntityState.Added,
                        Entry = entry,
                        EntityName = name,
                        Action = $"Created {Display(name)}"
                    });
                }
                else if (entry.State == EntityState.Deleted)
                {
                    pending.Add(new PendingAudit
                    {
                        State = EntityState.Deleted,
                        EntityName = name,
                        EntityId = KeyOf(entry),
                        Action = $"Deleted {Display(name)}",
                        OldValues = AuditJson.Serialize(Snapshot(entry, original: true))
                    });
                }
                else
                {
                    var changed = entry.Properties
                        .Where(property => property.IsModified
                            && !IgnoredProperties.Contains(property.Metadata.Name)
                            && !Equals(property.OriginalValue, property.CurrentValue))
                        .ToList();

                    if (changed.Count == 0)
                    {
                        continue;
                    }

                    pending.Add(new PendingAudit
                    {
                        State = EntityState.Modified,
                        EntityName = name,
                        EntityId = KeyOf(entry),
                        Action = ModifiedAction(name, changed),
                        OldValues = AuditJson.Serialize(
                            changed.ToDictionary(property => property.Metadata.Name, property => property.OriginalValue)),
                        NewValues = AuditJson.Serialize(
                            changed.ToDictionary(property => property.Metadata.Name, property => property.CurrentValue))
                    });
                }
            }
        }

        private static string ModifiedAction(string entityName, List<PropertyEntry> changed)
        {
            var display = Display(entityName);
            var current = changed.ToDictionary(property => property.Metadata.Name, property => property.CurrentValue);

            if (current.TryGetValue("IsActive", out var isActive) && isActive is bool active)
            {
                return active ? $"Reactivated {display}" : $"Deactivated {display}";
            }

            if (entityName == nameof(Sale)
                && current.TryGetValue("Status", out var status)
                && status?.ToString() == nameof(SaleStatus.Voided))
            {
                return "Voided Sale";
            }

            if (current.TryGetValue("IsCompleted", out var isCompleted) && isCompleted is bool done)
            {
                return done ? $"Completed {display}" : $"Reopened {display}";
            }

            return $"Updated {display}";
        }

        private List<AuditLog> Materialize()
        {
            var collected = pending.ToList();
            pending.Clear();

            if (collected.Count == 0)
            {
                return [];
            }

            var user = httpContextAccessor.HttpContext?.User;
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            var userName = user?.Identity?.Name;
            var now = DateTime.UtcNow;

            return collected.Select(item =>
            {
                var entityId = item.EntityId;
                var newValues = item.NewValues;

                if (item.State == EntityState.Added && item.Entry is not null)
                {
                    entityId = KeyOf(item.Entry);
                    newValues = AuditJson.Serialize(Snapshot(item.Entry, original: false));
                }

                return AuditLog.Record(
                    userId,
                    userName,
                    item.Action,
                    item.EntityName,
                    entityId,
                    item.OldValues,
                    newValues,
                    now);
            }).ToList();
        }

        private async Task WriteBestEffortAsync(
            IReadOnlyList<AuditLog> rows,
            CancellationToken cancellationToken)
        {
            if (rows.Count == 0)
            {
                return;
            }

            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider
                    .GetRequiredService<AuditLogWriter>()
                    .WriteManyAsync(rows, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not write {Count} audit entries.", rows.Count);
            }
        }

        private static string? KeyOf(EntityEntry entry)
        {
            var key = entry.Metadata.FindPrimaryKey();
            if (key is null)
            {
                return null;
            }

            return string.Join("-", key.Properties.Select(property => entry.Property(property.Name).CurrentValue?.ToString()));
        }

        private static Dictionary<string, object?> Snapshot(EntityEntry entry, bool original)
        {
            return entry.Properties.ToDictionary(
                property => property.Metadata.Name,
                property => original ? property.OriginalValue : property.CurrentValue);
        }

        private static string Display(string entityName) => entityName switch
        {
            "FollowUp" => "Follow-up",
            "SaleReturn" => "Sale return",
            "CustomerNote" => "Customer note",
            _ => entityName
        };

        private sealed class PendingAudit
        {
            public EntityState State { get; set; }
            public EntityEntry? Entry { get; set; }
            public string EntityName { get; set; } = string.Empty;
            public string? EntityId { get; set; }
            public string Action { get; set; } = string.Empty;
            public string? OldValues { get; set; }
            public string? NewValues { get; set; }
        }
    }
}

using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Auditing;
using MyERP.Application.ReadModels.Auditing;
using MyERP.Application.Validation;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Persistence.Auditing;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Read side of the Admin Audit log. Filters and pages in the database,
    /// then flattens the stored before/after JSON into field changes.
    /// </summary>
    public class AuditLogQueryRepository(ApplicationDbContext db) : IAuditLogQueryRepository
    {
        public async Task<AuditLogPageReadModel> GetPageAsync(
            AuditLogFilter filter,
            CancellationToken cancellationToken = default)
        {
            var page = QueryGuard.Page(filter.Page);
            var fromDate = QueryGuard.SaneDate(filter.FromDate);
            var toDate = QueryGuard.SaneDate(filter.ToDate);
            var pageSize = filter.PageSize > 0 ? filter.PageSize : AuditLogFilter.DefaultPageSize;

            var query = db.AuditLogs.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.EntityName))
            {
                query = query.Where(entry => entry.EntityName == filter.EntityName);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim();
                query = query.Where(entry =>
                    entry.Action.Contains(term) ||
                    entry.EntityName.Contains(term) ||
                    (entry.EntityID != null && entry.EntityID.Contains(term)) ||
                    (entry.UserName != null && entry.UserName.Contains(term)));
            }

            // The filter dates are the viewer's local calendar days; rows are stored in UTC.
            if (fromDate.HasValue)
            {
                var fromUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Local).ToUniversalTime();
                query = query.Where(entry => entry.CreatedAt >= fromUtc);
            }

            if (toDate.HasValue)
            {
                var toUtc = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
                query = query.Where(entry => entry.CreatedAt < toUtc);
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var rows = await query
                .OrderByDescending(entry => entry.CreatedAt)
                .ThenByDescending(entry => entry.AuditLogID)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(entry => new
                {
                    entry.AuditLogID,
                    entry.CreatedAt,
                    entry.UserName,
                    entry.Action,
                    entry.EntityName,
                    entry.EntityID,
                    entry.OldValues,
                    entry.NewValues
                })
                .ToListAsync(cancellationToken);

            return new AuditLogPageReadModel
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Items = rows.Select(row => new AuditLogEntryReadModel
                {
                    AuditLogID = row.AuditLogID,
                    CreatedAt = row.CreatedAt,
                    UserName = row.UserName,
                    Action = row.Action,
                    EntityName = row.EntityName,
                    EntityID = row.EntityID,
                    Changes = AuditJson.BuildChanges(row.OldValues, row.NewValues)
                }).ToList()
            };
        }

        public async Task<IReadOnlyList<string>> GetEntityNamesAsync(
            CancellationToken cancellationToken = default)
        {
            return await db.AuditLogs
                .AsNoTracking()
                .Select(entry => entry.EntityName)
                .Distinct()
                .OrderBy(name => name)
                .ToListAsync(cancellationToken);
        }
    }
}


using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Auditing;

namespace MyERP.Application.Queries.Auditing
{
    public sealed record AuditLogFilter(
        string? Search,
        string? EntityName,
        DateTime? FromDate,
        DateTime? ToDate,
        int Page = 1,
        int PageSize = AuditLogFilter.DefaultPageSize)
    {
        public const int DefaultPageSize = 50;
    }

    public sealed record GetAuditLogPageQuery(
        string? Search,
        string? EntityName,
        DateTime? FromDate,
        DateTime? ToDate,
        int Page = 1) : IQuery<AuditLogPageReadModel>;

    public interface IAuditLogQueryRepository
    {
        Task<AuditLogPageReadModel> GetPageAsync(
            AuditLogFilter filter,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> GetEntityNamesAsync(
            CancellationToken cancellationToken = default);
    }
}

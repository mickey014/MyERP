using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Auditing;
using MyERP.Application.ReadModels.Auditing;

namespace MyERP.Application.QueryHandlers
{
    public sealed class AuditLogQueryHandlers(IAuditLogQueryRepository queries)
        : IQueryHandler<GetAuditLogPageQuery, AuditLogPageReadModel>
    {
        public async Task<AuditLogPageReadModel> Handle(
            GetAuditLogPageQuery query,
            CancellationToken cancellationToken)
        {
            var page = await queries.GetPageAsync(
                new AuditLogFilter(
                    query.Search,
                    query.EntityName,
                    query.FromDate,
                    query.ToDate,
                    query.Page),
                cancellationToken);

            page.EntityNames = await queries.GetEntityNamesAsync(cancellationToken);
            return page;
        }
    }
}

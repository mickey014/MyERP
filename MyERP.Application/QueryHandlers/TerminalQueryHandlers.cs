using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Terminal;
using MyERP.Application.ReadModels.Terminal;

namespace MyERP.Application.QueryHandlers
{
    /// <summary>Read side of the Terminal. Returns read models only.</summary>
    public sealed class TerminalQueryHandlers(ITerminalQueryRepository queries)
        : IQueryHandler<GetTerminalQuery, TerminalReadModel>,
          IQueryHandler<GetCustomerByKeyQuery, CustomerLookupReadModel?>
    {
        public Task<TerminalReadModel> Handle(
            GetTerminalQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetAsync(cancellationToken);
        }

        public Task<CustomerLookupReadModel?> Handle(
            GetCustomerByKeyQuery query,
            CancellationToken cancellationToken)
        {
            return queries.GetCustomerByKeyAsync(query.IdempotencyKey, cancellationToken);
        }
    }
}

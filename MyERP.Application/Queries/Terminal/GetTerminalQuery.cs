using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Terminal;

namespace MyERP.Application.Queries.Terminal
{
    public sealed record GetTerminalQuery
        : IQuery<TerminalReadModel>;

    /// <summary>Reads back the customer a quick-add created, by its idempotency key.</summary>
    public sealed record GetCustomerByKeyQuery(Guid IdempotencyKey)
        : IQuery<CustomerLookupReadModel?>;
}

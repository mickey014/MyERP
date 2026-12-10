using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Queries.Customers;
using MyERP.Application.ReadModels.Customers;

namespace MyERP.Application.QueryHandlers;

/// <summary>
/// Every Customer query in one class, one Handle method per query.
/// Read side: read models only, never entities, never changes state.
/// </summary>
public sealed class CustomerQueryHandlers(ICustomerQueryRepository queries)
    : IQueryHandler<GetCustomersQuery, IReadOnlyList<CustomerReadModel>>,
      IQueryHandler<GetCustomerByIdQuery, CustomerReadModel?>,
      IQueryHandler<GetCustomerProfileQuery, CustomerProfileReadModel?>
{
    public async Task<IReadOnlyList<CustomerReadModel>> Handle(
        GetCustomersQuery query,
        CancellationToken cancellationToken)
    {
        return await queries.GetAllAsync(
            query.Search,
            query.IncludeInactive,
            cancellationToken);
    }

    /// <summary>Returns null when the customer does not exist.</summary>
    public Task<CustomerReadModel?> Handle(
        GetCustomerByIdQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetByIdAsync(query.CustomerId, cancellationToken);
    }

    /// <summary>Returns null when the customer does not exist.</summary>
    public Task<CustomerProfileReadModel?> Handle(
        GetCustomerProfileQuery query,
        CancellationToken cancellationToken)
    {
        return queries.GetProfileAsync(query.CustomerId, cancellationToken);
    }
}

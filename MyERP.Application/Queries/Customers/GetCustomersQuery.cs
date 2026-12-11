using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Customers;

namespace MyERP.Application.Queries.Customers;

public sealed record GetCustomersQuery(
    string? Search = null,
    bool IncludeInactive = true)
    : IQuery<IReadOnlyList<CustomerReadModel>>;

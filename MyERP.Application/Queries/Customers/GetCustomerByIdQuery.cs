using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Customers;

namespace MyERP.Application.Queries.Customers;

public sealed record GetCustomerByIdQuery(int CustomerId) : IQuery<CustomerReadModel?>;

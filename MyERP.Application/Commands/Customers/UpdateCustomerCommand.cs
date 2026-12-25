using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Customers;

namespace MyERP.Application.Commands.Customers;

public sealed record UpdateCustomerCommand(int CustomerId, CustomerRequestDto Request) : ICommand;

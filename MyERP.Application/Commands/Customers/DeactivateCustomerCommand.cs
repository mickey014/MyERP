using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Customers;

public sealed record DeactivateCustomerCommand(int CustomerId) : ICommand;

using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Customers;

public sealed record ActivateCustomerCommand(int CustomerId) : ICommand;

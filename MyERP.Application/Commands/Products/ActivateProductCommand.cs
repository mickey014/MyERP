using MyERP.Application.Abstractions.Messaging;

namespace MyERP.Application.Commands.Products
{
    public sealed record ActivateProductCommand(int ProductId) : ICommand;
}

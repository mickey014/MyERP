using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Products;

namespace MyERP.Application.Commands.Products
{
    public sealed record UpdateProductCommand(int ProductId, ProductRequestDto Request) : ICommand;
}

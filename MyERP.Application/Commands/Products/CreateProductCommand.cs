using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Products;

namespace MyERP.Application.Commands.Products
{
    /// <summary>
    /// Creating a product is not naturally repeat-safe, so it carries an
    /// idempotency key. Update/activate/deactivate end in the same state
    /// however often they run.
    /// </summary>
    public sealed record CreateProductCommand(ProductRequestDto Request, Guid IdempotencyKey)
        : ICommand, IIdempotentCommand;
}

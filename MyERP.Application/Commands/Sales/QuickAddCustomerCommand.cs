using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Sales;

namespace MyERP.Application.Commands.Sales
{
    public sealed record QuickAddCustomerCommand(QuickAddCustomerRequestDto Request)
        : ICommand, IIdempotentCommand
    {
        public Guid IdempotencyKey => Request.IdempotencyKey;
    }
}

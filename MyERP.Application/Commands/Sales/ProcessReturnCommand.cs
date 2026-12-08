using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Sales;

namespace MyERP.Application.Commands.Sales
{
    public sealed record ProcessReturnCommand(ProcessReturnRequestDto Request)
        : ICommand, IIdempotentCommand
    {
        public Guid IdempotencyKey => Request.IdempotencyKey;
    }
}

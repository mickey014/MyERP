using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Dtos.Sales;

namespace MyERP.Application.Commands.Sales
{
    public sealed record ProcessReturnCommand(
        ProcessReturnRequestDto Request,
        string? CreatedBy = null)
        : ICommand, IIdempotentCommand
    {
        public Guid IdempotencyKey => Request.IdempotencyKey;
    }
}

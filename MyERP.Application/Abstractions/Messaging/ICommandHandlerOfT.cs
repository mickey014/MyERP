using MediatR;
using MyERP.Application.Common;

namespace MyERP.Application.Abstractions.Messaging;

public interface ICommandHandler<in TCommand, TValue> : IRequestHandler<TCommand, Result<TValue>>
    where TCommand : ICommand<TValue>
{
}

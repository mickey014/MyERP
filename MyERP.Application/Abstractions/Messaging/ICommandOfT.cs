using MediatR;
using MyERP.Application.Common;

namespace MyERP.Application.Abstractions.Messaging;

/// <summary>A request to change state that returns a value on success (e.g. the new ID).</summary>
public interface ICommand<TValue> : IRequest<Result<TValue>>
{
}

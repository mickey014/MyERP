using MediatR;
using MyERP.Application.Common;

namespace MyERP.Application.Abstractions.Messaging;

/// <summary>A request to change state. Does not return data on success.</summary>
public interface ICommand : IRequest<Result>
{
}

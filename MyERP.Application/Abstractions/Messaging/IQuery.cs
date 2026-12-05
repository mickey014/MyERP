using MediatR;

namespace MyERP.Application.Abstractions.Messaging;

/// <summary>A request to read data. Must never change state.</summary>
public interface IQuery<TResponse> : IRequest<TResponse>
{
}

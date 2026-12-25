using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Commands.Security;
using MyERP.Application.Common;

namespace MyERP.Application.CommandHandlers;

public sealed class UserAdminCommandHandlers(IUserAdminService userAdmin)
    : ICommandHandler<CreateUserCommand>,
      ICommandHandler<UpdateUserCommand>,
      ICommandHandler<SetUserActiveCommand>
{
    public Task<Result> Handle(
        CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;
        return userAdmin.CreateAsync(
            request.FullName,
            request.Email,
            request.Password,
            request.Role,
            request.AccessExpiresAtUtc,
            cancellationToken);
    }

    public Task<Result> Handle(
        UpdateUserCommand command,
        CancellationToken cancellationToken)
    {
        var request = command.Request;
        return userAdmin.UpdateAsync(
            command.UserId,
            request.FullName,
            request.Role,
            request.NewPassword,
            request.AccessExpiresAtUtc,
            command.ActorId,
            cancellationToken);
    }

    public Task<Result> Handle(
        SetUserActiveCommand command,
        CancellationToken cancellationToken)
    {
        return userAdmin.SetActiveAsync(
            command.UserId,
            command.Active,
            command.ActorId,
            cancellationToken);
    }
}

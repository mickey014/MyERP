using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Queries.Security;
using MyERP.Application.ReadModels.Security;

namespace MyERP.Application.QueryHandlers;

public sealed class UserAdminQueryHandlers(IUserAdminService userAdmin)
    : IQueryHandler<GetAdminUsersQuery, IReadOnlyList<AdminUser>>,
      IQueryHandler<GetAdminUserQuery, AdminUser?>
{
    public Task<IReadOnlyList<AdminUser>> Handle(
        GetAdminUsersQuery query,
        CancellationToken cancellationToken)
        => userAdmin.ListAsync(cancellationToken);

    public Task<AdminUser?> Handle(
        GetAdminUserQuery query,
        CancellationToken cancellationToken)
        => userAdmin.GetAsync(query.UserId, cancellationToken);
}

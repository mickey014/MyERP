using MyERP.Application.Abstractions.Messaging;
using MyERP.Application.ReadModels.Security;

namespace MyERP.Application.Queries.Security;

public sealed record GetAdminUsersQuery : IQuery<IReadOnlyList<AdminUser>>;

public sealed record GetAdminUserQuery(string UserId) : IQuery<AdminUser?>;

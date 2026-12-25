using Microsoft.EntityFrameworkCore;
using MyERP.Application.Queries.Crm;
using MyERP.Application.ReadModels.Crm;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Repository
{
    /// <summary>
    /// Identity-backed ownership lookups. Deactivation is a lockout, so an
    /// active user is one whose lockout has ended (or was never set). Names
    /// deliberately include deactivated accounts so old records still show
    /// who owned them.
    /// </summary>
    public sealed class AssigneeRepository(ApplicationDbContext applicationDbContext)
        : IAssigneeRepository, IAssigneeQueryRepository
    {
        public async Task<bool> IsActiveCrmUserAsync(
            string userId,
            CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var roleNames = AppRoles.CrmFull;

            return await (
                from user in applicationDbContext.Users.AsNoTracking()
                join userRole in applicationDbContext.UserRoles on user.Id equals userRole.UserId
                join role in applicationDbContext.Roles on userRole.RoleId equals role.Id
                where user.Id == userId
                    && role.Name != null
                    && roleNames.Contains(role.Name)
                    && (user.LockoutEnd == null || user.LockoutEnd <= now)
                select user.Id)
                .AnyAsync(cancellationToken);
        }

        public async Task<AssigneeOptionsReadModel> GetOptionsAsync(
            string? selectedId = null,
            CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var roleNames = AppRoles.CrmFull;

            var people = await (
                from user in applicationDbContext.Users.AsNoTracking()
                join userRole in applicationDbContext.UserRoles on user.Id equals userRole.UserId
                join role in applicationDbContext.Roles on userRole.RoleId equals role.Id
                where role.Name != null
                    && roleNames.Contains(role.Name)
                    && (user.LockoutEnd == null || user.LockoutEnd <= now)
                select new { user.Id, user.FullName, user.Email })
                .Distinct()
                .ToListAsync(cancellationToken);

            var users = people
                .Select(person => new AssigneeOptionReadModel
                {
                    Id = person.Id,
                    Name = DisplayName(person.FullName, person.Email)
                })
                .OrderBy(option => option.Name)
                .ToList();

            var selected = string.IsNullOrWhiteSpace(selectedId) ? null : selectedId.Trim();

            // The record's current owner may have been deactivated or moved to a
            // role that cannot work the pipeline. Keep them as a selected option
            // so saving other fields does not silently unassign the record.
            if (selected is not null && users.All(option => option.Id != selected))
            {
                var names = await GetNamesAsync(new[] { selected }, cancellationToken);
                var label = names.TryGetValue(selected, out var name) ? name : "Unknown user";

                users.Add(new AssigneeOptionReadModel
                {
                    Id = selected,
                    Name = label,
                    IsActive = false
                });
            }

            return new AssigneeOptionsReadModel { Users = users };
        }

        public async Task<IReadOnlyDictionary<string, string>> GetNamesAsync(
            IEnumerable<string?> ids,
            CancellationToken cancellationToken = default)
        {
            var wanted = ids
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!.Trim())
                .Distinct()
                .ToList();

            if (wanted.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            var people = await applicationDbContext.Users
                .AsNoTracking()
                .Where(user => wanted.Contains(user.Id))
                .Select(user => new { user.Id, user.FullName, user.Email })
                .ToListAsync(cancellationToken);

            return people.ToDictionary(
                person => person.Id,
                person => DisplayName(person.FullName, person.Email));
        }

        private static string DisplayName(string? fullName, string? email)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                return fullName;
            }

            return string.IsNullOrWhiteSpace(email) ? "(no name)" : email;
        }
    }
}

using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Ownership rules shared by Leads, Opportunities, Activities and Follow-ups:
    /// a new owner must be an active CRM-full user, while an existing owner who
    /// later became inactive may stay assigned.
    /// </summary>
    public class AssigneeDomainService(IAssigneeRepository assignees)
    {
        /// <exception cref="DomainException">The requested owner is not an active CRM-full user (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureValidAsync(
            string? requested,
            string? current,
            CancellationToken cancellationToken = default)
        {
            var requestedId = string.IsNullOrWhiteSpace(requested) ? null : requested.Trim();
            var currentId = string.IsNullOrWhiteSpace(current) ? null : current.Trim();

            // Clearing the owner is always allowed; saving an unchanged owner is
            // allowed even if that account has since been deactivated.
            if (requestedId is null || requestedId == currentId)
            {
                return;
            }

            if (!await assignees.IsActiveCrmUserAsync(requestedId, cancellationToken))
            {
                throw new DomainException(ErrorKind.Validation, "Choose someone from the list.");
            }
        }
    }
}

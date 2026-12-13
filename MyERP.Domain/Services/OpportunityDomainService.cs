using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Opportunity rules that cannot be decided by one deal alone: the chosen
    /// stage must be a real pipeline row and the deal must belong to a real
    /// customer.
    /// </summary>
    public class OpportunityDomainService(
        IOpportunityRepository opportunities,
        ICustomerRepository customers)
    {
        /// <exception cref="DomainException">The stage does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureStageExistsAsync(
            int opportunityStageId,
            CancellationToken cancellationToken = default)
        {
            if (!await opportunities.StageExistsAsync(opportunityStageId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected stage does not exist.");
            }
        }

        /// <exception cref="DomainException">The customer does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureCustomerExistsAsync(
            int customerId,
            CancellationToken cancellationToken = default)
        {
            if (!await customers.ExistsAsync(customerId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected customer does not exist.");
            }
        }
    }
}

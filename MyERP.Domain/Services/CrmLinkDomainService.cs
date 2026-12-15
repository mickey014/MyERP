using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Activities and Follow-ups both attach to a Customer, a Lead, and/or an
    /// Opportunity, all optional. This holds the rules those two slices would
    /// otherwise duplicate: at least one link, every chosen record exists, the
    /// links agree about the customer, and a lead/deal's owner becomes the
    /// activity's customer so it shows on that profile too.
    /// </summary>
    public class CrmLinkDomainService(
        ICustomerRepository customers,
        ILeadRepository leads,
        IOpportunityRepository opportunities)
    {
        /// <exception cref="DomainException">The links are missing or inconsistent.</exception>
        public async Task EnsureValidLinkAsync(
            int? customerId,
            int? leadId,
            int? opportunityId,
            CancellationToken cancellationToken = default)
        {
            if (customerId is null && leadId is null && opportunityId is null)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "Link this to a customer, a lead, or an opportunity.");
            }

            if (customerId.HasValue &&
                !await customers.ExistsAsync(customerId.Value, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected customer does not exist.");
            }

            if (leadId.HasValue &&
                !await leads.LeadExistsAsync(leadId.Value, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected lead does not exist.");
            }

            if (opportunityId.HasValue &&
                !await opportunities.OpportunityExistsAsync(opportunityId.Value, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected opportunity does not exist.");
            }

            if (customerId.HasValue && leadId.HasValue)
            {
                var owner = await leads.FindCustomerIdAsync(leadId.Value, cancellationToken);

                if (owner.HasValue && owner.Value != customerId.Value)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "That lead is linked to a different customer than the one selected.");
                }
            }

            if (customerId.HasValue && opportunityId.HasValue)
            {
                var owner = await opportunities.FindCustomerIdAsync(
                    opportunityId.Value,
                    cancellationToken);

                if (owner.HasValue && owner.Value != customerId.Value)
                {
                    throw new DomainException(
                        ErrorKind.Validation,
                        "That opportunity belongs to a different customer than the one selected.");
                }
            }
        }

        /// <summary>
        /// A deal or a lead that belongs to a customer should also show up on
        /// that customer's profile, so when only one of them is chosen this
        /// returns the customer it belongs to.
        /// </summary>
        public async Task<int?> ResolveCustomerIdAsync(
            int? customerId,
            int? leadId,
            int? opportunityId,
            CancellationToken cancellationToken = default)
        {
            if (customerId.HasValue)
            {
                return customerId;
            }

            if (opportunityId.HasValue)
            {
                return await opportunities.FindCustomerIdAsync(
                    opportunityId.Value,
                    cancellationToken);
            }

            if (leadId.HasValue)
            {
                return await leads.FindCustomerIdAsync(leadId.Value, cancellationToken);
            }

            return null;
        }
    }
}

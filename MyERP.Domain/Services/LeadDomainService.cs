using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;

namespace MyERP.Domain.Services
{
    /// <summary>
    /// Lead rules that cannot be decided by one lead alone: the selected
    /// status and source must be real lookup rows, and conversion needs the
    /// pipeline's "Converted" status.
    /// </summary>
    public class LeadDomainService(ILeadRepository leads)
    {
        /// <exception cref="DomainException">The status does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureStatusExistsAsync(
            int leadStatusId,
            CancellationToken cancellationToken = default)
        {
            if (!await leads.StatusExistsAsync(leadStatusId, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected status does not exist.");
            }
        }

        /// <param name="leadSourceId">Null means "(Unknown)", which is allowed.</param>
        /// <exception cref="DomainException">The source does not exist (<see cref="ErrorKind.Validation"/>).</exception>
        public async Task EnsureSourceExistsAsync(
            int? leadSourceId,
            CancellationToken cancellationToken = default)
        {
            if (leadSourceId is null)
            {
                return;
            }

            if (!await leads.SourceExistsAsync(leadSourceId.Value, cancellationToken))
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "The selected source does not exist.");
            }
        }

        /// <summary>
        /// A customer needs both a first and a last name, and a lead carries a
        /// single name. A one-word lead cannot supply both, so it is refused
        /// instead of inventing a surname.
        /// </summary>
        /// <exception cref="DomainException">The lead name has no surname (<see cref="ErrorKind.Validation"/>).</exception>
        public void EnsureNameCanBecomeCustomer(Lead lead)
        {
            var (_, lastName) = lead.SplitCustomerName();

            if (lastName.Length == 0)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    "This lead's name is a single word, so it cannot become a customer. Add a last name to the lead first.");
            }
        }

        /// <exception cref="DomainException">The lookup table has no "Converted" row.</exception>
        public async Task<int> GetConvertedStatusIdAsync(
            CancellationToken cancellationToken = default)
        {
            var convertedStatusId = await leads.FindStatusIdByNameAsync(
                LeadStatus.ConvertedName,
                cancellationToken);

            if (convertedStatusId is null)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"The \"{LeadStatus.ConvertedName}\" status is missing from the database.");
            }

            return convertedStatusId.Value;
        }
    }
}

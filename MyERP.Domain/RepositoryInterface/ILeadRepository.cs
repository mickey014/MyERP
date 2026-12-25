using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Write side of Leads, plus the small lookup reads a lead rule needs
    /// (does the status/source exist?). List and edit reads go through the
    /// read side instead.
    /// </summary>
    public interface ILeadRepository : IGenericRepository<Lead>
    {
        Task<bool> StatusExistsAsync(
            int leadStatusId,
            CancellationToken cancellationToken = default);

        Task<bool> SourceExistsAsync(
            int leadSourceId,
            CancellationToken cancellationToken = default);

        /// <summary>Returns null when no status carries that name.</summary>
        Task<int?> FindStatusIdByNameAsync(
            string name,
            CancellationToken cancellationToken = default);

        /// <summary>Answers "does this lead exist?" for the slices that link to one.</summary>
        Task<bool> LeadExistsAsync(
            int leadId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// The customer this lead belongs to, or null when it is still a
        /// prospect with no customer record. The lead's existence is a separate
        /// question (<see cref="LeadExistsAsync"/>).
        /// </summary>
        Task<int?> FindCustomerIdAsync(
            int leadId,
            CancellationToken cancellationToken = default);
    }
}

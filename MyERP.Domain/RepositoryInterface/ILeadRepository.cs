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
    }
}

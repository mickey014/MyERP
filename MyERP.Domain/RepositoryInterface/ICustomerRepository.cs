using MyERP.Domain.Entities;

namespace MyERP.Domain.RepositoryInterface
{
    /// <summary>
    /// Write side of Customers. A replayed quick-add is read back through the
    /// read side (<c>ITerminalQueryRepository</c>), not through the repository.
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        /// <summary>Stages a note for this customer's history.</summary>
        Task AddNoteAsync(CustomerNote note);

        /// <summary>Answers "does this customer exist?" for the slices that link to one.</summary>
        Task<bool> ExistsAsync(
            int customerId,
            CancellationToken cancellationToken = default);

        /// <summary>True only when the customer exists and is active (usable for checkout).</summary>
        Task<bool> IsActiveAsync(
            int customerId,
            CancellationToken cancellationToken = default);
    }
}

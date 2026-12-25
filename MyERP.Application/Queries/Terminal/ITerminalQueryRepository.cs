using MyERP.Application.ReadModels.Terminal;

namespace MyERP.Application.Queries.Terminal
{
    public interface ITerminalQueryRepository
    {
        /// <summary>Products, categories, active payment methods and active customers in one read.</summary>
        Task<TerminalReadModel> GetAsync(CancellationToken cancellationToken = default);

        Task<CustomerLookupReadModel?> GetCustomerByKeyAsync(
            Guid idempotencyKey,
            CancellationToken cancellationToken = default);
    }
}

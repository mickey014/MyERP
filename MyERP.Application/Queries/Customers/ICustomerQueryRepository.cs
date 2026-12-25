using MyERP.Application.ReadModels.Customers;

namespace MyERP.Application.Queries.Customers;

/// <summary>
/// Read side of Customers. The CRM screens and the profile page both read
/// through this; writes never go through it.
/// </summary>
public interface ICustomerQueryRepository
{
    Task<IReadOnlyList<CustomerReadModel>> GetAllAsync(
        string? search = null,
        bool includeInactive = true,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the customer does not exist.</summary>
    Task<CustomerReadModel?> GetByIdAsync(
        int customerId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the customer does not exist.</summary>
    Task<CustomerProfileReadModel?> GetProfileAsync(
        int customerId,
        CancellationToken cancellationToken = default);
}

namespace MyERP.Application.Abstractions.Security;

/// <summary>
/// Deactivates accounts whose administrator-set access expiry has passed.
/// </summary>
public interface IAccessExpiryService
{
    /// <summary>
    /// Deactivates every active account whose expiry is at or before now and
    /// returns how many accounts were deactivated.
    /// </summary>
    Task<int> DeactivateExpiredAsync(CancellationToken cancellationToken = default);
}

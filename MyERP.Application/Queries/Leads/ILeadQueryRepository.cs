using MyERP.Application.ReadModels.Leads;

namespace MyERP.Application.Queries.Leads;

/// <summary>
/// Read side of Leads. The CRM screens and the customer profile both read
/// through this; writes never go through it.
/// </summary>
public interface ILeadQueryRepository
{
    Task<LeadListReadModel> GetListAsync(
        string? search = null,
        int? leadStatusId = null,
        string? assignedTo = null,
        CancellationToken cancellationToken = default);

    /// <summary>Returns null when the lead does not exist.</summary>
    Task<LeadReadModel?> GetByIdAsync(
        int leadId,
        CancellationToken cancellationToken = default);

    Task<LeadFormOptionsReadModel> GetFormOptionsAsync(
        CancellationToken cancellationToken = default);
}

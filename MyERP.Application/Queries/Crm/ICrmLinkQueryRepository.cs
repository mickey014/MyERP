using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.Queries.Crm;

/// <summary>
/// Read side of the three CRM links Activities and Follow-ups share. An
/// already-selected record is always included, even when it is inactive or
/// closed, so editing never silently drops a link.
/// </summary>
public interface ICrmLinkQueryRepository
{
    Task<CrmLinkOptionsReadModel> GetOptionsAsync(
        int? customerId = null,
        int? leadId = null,
        int? opportunityId = null,
        CancellationToken cancellationToken = default);
}

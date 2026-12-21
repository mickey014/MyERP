using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.Queries.Crm;

/// <summary>
/// Read side of CRM ownership: dropdown choices and display names. Names
/// include deactivated accounts so historical rows still show who owned them.
/// </summary>
public interface IAssigneeQueryRepository
{
    /// <summary>
    /// Active CRM-full users, ordered by display name. When <paramref name="selectedId"/>
    /// is not among them, it is appended (marked inactive) so a stored owner is
    /// never dropped from the form.
    /// </summary>
    Task<AssigneeOptionsReadModel> GetOptionsAsync(
        string? selectedId = null,
        CancellationToken cancellationToken = default);

    /// <summary>Maps owner ids to display names; deactivated accounts included.</summary>
    Task<IReadOnlyDictionary<string, string>> GetNamesAsync(
        IEnumerable<string?> ids,
        CancellationToken cancellationToken = default);
}

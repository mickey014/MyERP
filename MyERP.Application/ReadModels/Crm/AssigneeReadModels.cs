namespace MyERP.Application.ReadModels.Crm;

/// <summary>One person in the "Assigned to" dropdown.</summary>
public class AssigneeOptionReadModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// False only for the record's already-selected owner, retained so editing
    /// other fields does not silently unassign them.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>Active CRM-full users, plus the current owner when they are no longer active.</summary>
public class AssigneeOptionsReadModel
{
    public IReadOnlyList<AssigneeOptionReadModel> Users { get; set; } = [];
}

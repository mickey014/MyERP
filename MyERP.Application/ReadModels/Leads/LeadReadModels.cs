namespace MyERP.Application.ReadModels.Leads;

/// <summary>One row in the leads table.</summary>
public class LeadSummaryReadModel
{
    public int LeadID { get; set; }
    public string LeadName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? SourceName { get; set; }
    public decimal? EstimatedValue { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int? CustomerID { get; set; }
    public string? AssignedTo { get; set; }
    public string? OwnerName { get; set; }
}

/// <summary>One clickable pipeline chip: a status and how many leads sit in it.</summary>
public class LeadStatusCountReadModel
{
    public int LeadStatusID { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>
/// The leads list plus its pipeline chips. Counts always describe every lead,
/// even when the list itself is narrowed to one status or a search term.
/// </summary>
public class LeadListReadModel
{
    public bool Mine { get; set; }
    public int TotalCount { get; set; }
    public IReadOnlyList<LeadStatusCountReadModel> Statuses { get; set; } = [];
    public IReadOnlyList<LeadSummaryReadModel> Items { get; set; } = [];
}

/// <summary>The Edit page, pre-filled with the lead as it is stored.</summary>
public class LeadReadModel
{
    public int LeadID { get; set; }
    public int? CustomerID { get; set; }
    public string LeadName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public int? LeadSourceID { get; set; }
    public int LeadStatusID { get; set; }
    public decimal? EstimatedValue { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
}

/// <summary>One option in the status or source dropdown.</summary>
public class LeadOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>The dropdown lookups the Create and Edit forms need.</summary>
public class LeadFormOptionsReadModel
{
    /// <summary>Every pipeline status, in display order.</summary>
    public IReadOnlyList<LeadOptionReadModel> Statuses { get; set; } = [];

    /// <summary>Active sources only; "(Unknown)" is the form's own empty choice.</summary>
    public IReadOnlyList<LeadOptionReadModel> Sources { get; set; } = [];
}

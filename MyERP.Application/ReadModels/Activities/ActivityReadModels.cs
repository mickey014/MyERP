using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.ReadModels.Activities;

/// <summary>The Activities list: filters, the type chips, and the rows.</summary>
public class ActivityListReadModel
{
    public bool Mine { get; set; }
    public string? Search { get; set; }

    public int? ActivityTypeId { get; set; }

    /// <summary>"open", "completed", or null for both.</summary>
    public string? Status { get; set; }

    public IReadOnlyList<ActivityTypeOptionReadModel> Types { get; set; } = [];

    public IReadOnlyList<ActivityRowReadModel> Items { get; set; } = [];
}

/// <summary>One activity type in the list filter and the form dropdown.</summary>
public class ActivityTypeOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>What every activity row shows, including what it is linked to.</summary>
public class ActivityRowReadModel
{
    public long ActivityID { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; }
    public bool IsCompleted { get; set; }

    public int? CustomerID { get; set; }
    public string? CustomerName { get; set; }
    public int? LeadID { get; set; }
    public string? LeadName { get; set; }
    public int? OpportunityID { get; set; }
    public string? OpportunityName { get; set; }
    public string? AssignedTo { get; set; }
    public string? OwnerName { get; set; }
}

/// <summary>The Edit page, pre-filled with the activity as it is stored.</summary>
public class ActivityReadModel : ActivityRowReadModel
{
    public int ActivityTypeID { get; set; }
    public string? Description { get; set; }
}

/// <summary>The type dropdown plus the three link dropdowns the Create form needs.</summary>
public class ActivityFormOptionsReadModel
{
    public IReadOnlyList<ActivityTypeOptionReadModel> Types { get; set; } = [];

    public CrmLinkOptionsReadModel Links { get; set; } = new();
}

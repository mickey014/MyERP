using MyERP.Application.ReadModels.Crm;

namespace MyERP.Application.ReadModels.FollowUps;

/// <summary>The Follow-ups list: the status pills, their counts, and the rows.</summary>
public class FollowUpListReadModel
{
    public bool Mine { get; set; }

    /// <summary>"pending", "overdue", "completed", or "all".</summary>
    public string Status { get; set; } = "pending";

    public string? Search { get; set; }

    public int PendingCount { get; set; }
    public int OverdueCount { get; set; }
    public int CompletedCount { get; set; }
    public int TotalCount { get; set; }

    public IReadOnlyList<FollowUpRowReadModel> Items { get; set; } = [];
}

/// <summary>What every follow-up row shows, including what it is linked to.</summary>
public class FollowUpRowReadModel
{
    public int FollowUpID { get; set; }
    public DateTime DueDate { get; set; }
    public string? Notes { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Still open and due before today.</summary>
    public bool IsOverdue { get; set; }

    public int? CustomerID { get; set; }
    public string? CustomerName { get; set; }
    public int? LeadID { get; set; }
    public string? LeadName { get; set; }
    public int? OpportunityID { get; set; }
    public string? OpportunityName { get; set; }
    public string? AssignedTo { get; set; }
    public string? OwnerName { get; set; }
}

/// <summary>The Edit page, pre-filled with the follow-up as it is stored.</summary>
public class FollowUpReadModel
{
    public int FollowUpID { get; set; }
    public DateTime DueDate { get; set; }
    public string? Notes { get; set; }
    public string? AssignedTo { get; set; }

    public int? CustomerID { get; set; }
    public string? CustomerName { get; set; }
    public int? LeadID { get; set; }
    public string? LeadName { get; set; }
    public int? OpportunityID { get; set; }
    public string? OpportunityName { get; set; }
}

/// <summary>The three link dropdowns the Create form needs.</summary>
public class FollowUpFormOptionsReadModel
{
    public CrmLinkOptionsReadModel Links { get; set; } = new();
}

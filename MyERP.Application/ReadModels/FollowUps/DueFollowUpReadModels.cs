namespace MyERP.Application.ReadModels.FollowUps;

/// <summary>One follow-up in the navbar bell list, with its link context.</summary>
public class DueFollowUpReadModel
{
    public int FollowUpID { get; set; }
    public DateTime DueDate { get; set; }
    public string? Notes { get; set; }
    public string Context { get; set; } = string.Empty;
}

/// <summary>
/// The signed-in user's open follow-ups due today or already overdue. Counts
/// cover all of them; Items holds only the oldest few for the dropdown.
/// </summary>
public class DueFollowUpsReadModel
{
    public int Count { get; set; }
    public int OverdueCount { get; set; }
    public IReadOnlyList<DueFollowUpReadModel> Items { get; set; } = [];
}

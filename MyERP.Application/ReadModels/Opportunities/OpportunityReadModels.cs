namespace MyERP.Application.ReadModels.Opportunities;

/// <summary>
/// The opportunities board: how much is still in play, how much has been won,
/// and one column per pipeline stage.
/// </summary>
public class OpportunityBoardReadModel
{
    public bool Mine { get; set; }

    /// <summary>Count and value of deals still in play (not Won or Lost).</summary>
    public int OpenCount { get; set; }
    public decimal OpenValue { get; set; }
    public decimal WonValue { get; set; }

    public IReadOnlyList<OpportunityColumnReadModel> Columns { get; set; } = [];
}

/// <summary>One stage column, with its cards and their combined value.</summary>
public class OpportunityColumnReadModel
{
    public int OpportunityStageID { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>True for the Won and Lost stages.</summary>
    public bool IsClosed { get; set; }

    public decimal TotalValue { get; set; }
    public IReadOnlyList<OpportunityCardReadModel> Cards { get; set; } = [];
}

/// <summary>One deal card on the board.</summary>
public class OpportunityCardReadModel
{
    public int OpportunityID { get; set; }
    public string Name { get; set; } = string.Empty;
    public int CustomerID { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal EstimatedValue { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public int OpportunityStageID { get; set; }
    public string? AssignedTo { get; set; }
    public string? OwnerName { get; set; }

    /// <summary>Open deal whose expected close date is already past.</summary>
    public bool IsOverdue { get; set; }
}

/// <summary>The Edit page, pre-filled with the deal as it is stored.</summary>
public class OpportunityReadModel
{
    public int OpportunityID { get; set; }
    public int CustomerID { get; set; }
    public string Name { get; set; } = string.Empty;
    public int OpportunityStageID { get; set; }
    public decimal EstimatedValue { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    public string? Description { get; set; }
    public string? AssignedTo { get; set; }
}

/// <summary>One pipeline stage in the form's dropdown.</summary>
public class OpportunityOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>One customer in the form's dropdown.</summary>
public class CustomerOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CustomerCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

/// <summary>The stage and customer lookups the Create and Edit forms need.</summary>
public class OpportunityFormOptionsReadModel
{
    /// <summary>Every pipeline stage, in board order.</summary>
    public IReadOnlyList<OpportunityOptionReadModel> Stages { get; set; } = [];

    /// <summary>Active customers, plus the deal's current one even if inactive.</summary>
    public IReadOnlyList<CustomerOptionReadModel> Customers { get; set; } = [];
}

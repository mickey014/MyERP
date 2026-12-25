using MyERP.Domain.Enums;

namespace MyERP.Application.ReadModels.Customers;

/// <summary>One customer as the list and edit screens need it.</summary>
public class CustomerReadModel
{
    public int CustomerID { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// The customer profile page: contact card, purchase summary from the shared
/// POS Sales table, recent sales, and notes.
/// </summary>
public class CustomerProfileReadModel
{
    public int CustomerID { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Voided sales are excluded from these three purchase figures.</summary>
    public decimal TotalPurchases { get; set; }
    public int OrderCount { get; set; }
    public DateTime? LastPurchaseDate { get; set; }

    public IReadOnlyList<CustomerSaleReadModel> RecentSales { get; set; } = [];
    public IReadOnlyList<CustomerNoteReadModel> Notes { get; set; } = [];

    /// <summary>Leads captured for this customer (the profile's Leads tab).</summary>
    public IReadOnlyList<CustomerLeadReadModel> Leads { get; set; } = [];

    /// <summary>Deals belonging to this customer (the profile's Opportunities tab).</summary>
    public IReadOnlyList<CustomerOpportunityReadModel> Opportunities { get; set; } = [];

    /// <summary>Activities logged for this customer (the profile's Activities tab).</summary>
    public IReadOnlyList<CustomerActivityReadModel> Activities { get; set; } = [];

    /// <summary>Reminders for this customer (the profile's Follow-ups tab).</summary>
    public IReadOnlyList<CustomerFollowUpReadModel> FollowUps { get; set; } = [];
}

public class CustomerSaleReadModel
{
    public long SaleID { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DateTime SaleDate { get; set; }
    public decimal TotalAmount { get; set; }
    public SaleStatus Status { get; set; }
}

public class CustomerNoteReadModel
{
    public string Note { get; set; } = string.Empty;
    public string? CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CustomerLeadReadModel
{
    public int LeadID { get; set; }
    public string LeadName { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
    public decimal? EstimatedValue { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>One row in the profile's Opportunities tab.</summary>
public class CustomerOpportunityReadModel
{
    public int OpportunityID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StageName { get; set; } = string.Empty;
    public decimal EstimatedValue { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
}

/// <summary>One row in the profile's Activities tab.</summary>
public class CustomerActivityReadModel
{
    public long ActivityID { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public DateTime ActivityDate { get; set; }
    public bool IsCompleted { get; set; }
}

/// <summary>One row in the profile's Follow-ups tab.</summary>
public class CustomerFollowUpReadModel
{
    public int FollowUpID { get; set; }
    public DateTime DueDate { get; set; }
    public string? Notes { get; set; }
    public bool IsCompleted { get; set; }

    /// <summary>Still open and due before today.</summary>
    public bool IsOverdue { get; set; }
}

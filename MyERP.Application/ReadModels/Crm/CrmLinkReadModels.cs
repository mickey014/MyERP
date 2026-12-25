namespace MyERP.Application.ReadModels.Crm;

/// <summary>One customer in the "link to" dropdowns.</summary>
public class CrmCustomerOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

/// <summary>One lead in the "link to" dropdowns, with the status that hides it once closed.</summary>
public class CrmLeadOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StatusName { get; set; } = string.Empty;
}

/// <summary>One opportunity in the "link to" dropdowns, with its customer for context.</summary>
public class CrmOpportunityOptionReadModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
}

/// <summary>
/// The three link dropdowns Activities and Follow-ups share. Each list hides
/// inactive customers and closed leads/deals, except an already-selected one.
/// </summary>
public class CrmLinkOptionsReadModel
{
    public IReadOnlyList<CrmCustomerOptionReadModel> Customers { get; set; } = [];
    public IReadOnlyList<CrmLeadOptionReadModel> Leads { get; set; } = [];
    public IReadOnlyList<CrmOpportunityOptionReadModel> Opportunities { get; set; } = [];
}

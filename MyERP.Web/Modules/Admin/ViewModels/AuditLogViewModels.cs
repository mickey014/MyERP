using Microsoft.AspNetCore.Mvc.Rendering;

namespace MyERP.Web.Modules.Admin.ViewModels;

public class AuditLogIndexViewModel
{
    public string? Search { get; set; }
    public string? EntityName { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }

    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }

    public List<SelectListItem> EntityOptions { get; set; } = [];
    public List<AuditLogRowViewModel> Items { get; set; } = [];

    public bool HasFilters =>
        !string.IsNullOrEmpty(Search)
        || !string.IsNullOrEmpty(EntityName)
        || FromDate.HasValue
        || ToDate.HasValue;
}

public class AuditLogRowViewModel
{
    public long AuditLogID { get; set; }
    public DateTime When { get; set; }
    public string User { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityID { get; set; }
    public List<AuditChangeViewModel> Changes { get; set; } = [];
}

/// <summary>One field's before/after. Old is empty for a create, New for a delete.</summary>
public class AuditChangeViewModel
{
    public string Field { get; set; } = string.Empty;
    public string? Old { get; set; }
    public string? New { get; set; }
}

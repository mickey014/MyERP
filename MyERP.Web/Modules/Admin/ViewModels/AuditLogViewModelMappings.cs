using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.ReadModels.Auditing;

namespace MyERP.Web.Modules.Admin.ViewModels;

public static class AuditLogViewModelMappings
{
    public static AuditLogIndexViewModel ToIndexViewModel(
        this AuditLogPageReadModel page,
        string? search,
        string? entityName,
        DateTime? fromDate,
        DateTime? toDate) => new()
    {
        Search = search,
        EntityName = entityName,
        FromDate = fromDate,
        ToDate = toDate,
        Page = page.Page,
        TotalPages = page.TotalPages,
        TotalCount = page.TotalCount,
        EntityOptions = page.EntityNames
            .Select(name => new SelectListItem(name, name, name == entityName))
            .ToList(),
        Items = page.Items.Select(item => new AuditLogRowViewModel
        {
            AuditLogID = item.AuditLogID,
            // Stored as UTC; shown in the server's local time.
            When = DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc).ToLocalTime(),
            User = string.IsNullOrEmpty(item.UserName) ? "System" : item.UserName!,
            Action = item.Action,
            EntityName = item.EntityName,
            EntityID = item.EntityID,
            Changes = item.Changes.Select(change => new AuditChangeViewModel
            {
                Field = change.Field,
                Old = change.Old,
                New = change.New
            }).ToList()
        }).ToList()
    };
}

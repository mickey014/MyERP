using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.ReadModels.Crm;

namespace MyERP.Web.Modules.CRM.ViewModels.Shared;

/// <summary>
/// Turns the assignee read model into dropdown items: "(Unassigned)" first,
/// active CRM-full users next, and a retained inactive owner at the end.
/// </summary>
public static class AssigneeOptionMappings
{
    public static IReadOnlyList<SelectListItem> ToSelectList(
        AssigneeOptionsReadModel options,
        string? selectedId)
    {
        var selected = string.IsNullOrWhiteSpace(selectedId) ? null : selectedId.Trim();

        var items = new List<SelectListItem>
        {
            new("(Unassigned)", string.Empty, selected is null)
        };

        items.AddRange(options.Users.Select(option => new SelectListItem(
            option.IsActive ? option.Name : $"{option.Name} (no longer active)",
            option.Id,
            option.Id == selected)));

        return items;
    }
}

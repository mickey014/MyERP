namespace MyERP.Web.Modules.Module.ViewModels;

public class ModuleNavItemViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Policy { get; set; }
}

namespace MyERP.Web.ViewModels;

/// <summary>
/// The "Modules" dropdown in the top navbar: each module exposes a nested
/// submenu with the features (sidebar destinations) the signed-in user can open.
/// </summary>
public class MainNavViewModel
{
    public List<MainNavModuleViewModel> Modules { get; set; } = [];
}

public class MainNavModuleViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public List<MainNavFeatureViewModel> Features { get; set; } = [];
}

public class MainNavFeatureViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

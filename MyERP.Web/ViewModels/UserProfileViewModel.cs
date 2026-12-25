namespace MyERP.Web.ViewModels;

/// <summary>
/// The signed-in user's profile page: identity card plus the module shortcuts
/// they are allowed to open, grouped by area (Users, Audit log, Reports).
/// </summary>
public class UserProfileViewModel
{
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Initial { get; set; } = "?";
    public string Role { get; set; } = "No role";
    public List<UserProfileSectionViewModel> Sections { get; set; } = [];
}

public class UserProfileSectionViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public List<UserProfileLinkViewModel> Items { get; set; } = [];
}

public class UserProfileLinkViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
}

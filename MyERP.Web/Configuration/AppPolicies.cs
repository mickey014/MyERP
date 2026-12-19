using Microsoft.AspNetCore.Authorization;

namespace MyERP.Web.Configuration;

/// <summary>
/// Who can do what, in one place. Controllers and views refer to a policy by
/// name and never list roles themselves, so changing the access matrix means
/// editing this file only.
///
///   Administrator  everything, plus user management
///   Manager        POS (all) + CRM (all) + reports
///   Cashier        POS Terminal and Sales; customers
///   Sales          POS Terminal and Sales; all of CRM
///   CRM User       all of CRM; no POS
/// </summary>
public static class AppPolicies
{
    /// <summary>POS Dashboard, Terminal, and viewing Sales.</summary>
    public const string PosEnter = "POS.Enter";

    /// <summary>Products, Categories, Inventory, Payments, Returns, voiding a sale.</summary>
    public const string PosManage = "POS.Manage";

    /// <summary>The CRM Dashboard and Customers (including a cashier).</summary>
    public const string CrmEnter = "CRM.Enter";

    /// <summary>Leads, Opportunities, Activities, Follow-ups.</summary>
    public const string CrmFull = "CRM.Full";

    /// <summary>Sales, inventory, pipeline, and customer reports.</summary>
    public const string ReportsAccess = "Reports.Access";

    /// <summary>User management.</summary>
    public const string AdminOnly = "Admin.Only";

    public static void Register(AuthorizationOptions options)
    {
        // Anything without an explicit [Authorize] or [AllowAnonymous] requires
        // a signed-in user, so forgetting an attribute cannot leave a page open.
        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();

        options.AddPolicy(PosEnter, policy => policy.RequireRole(
            AppRoles.Administrator, AppRoles.Manager, AppRoles.Cashier, AppRoles.Sales));

        options.AddPolicy(PosManage, policy => policy.RequireRole(
            AppRoles.Administrator, AppRoles.Manager));

        options.AddPolicy(CrmEnter, policy => policy.RequireRole(
            AppRoles.Administrator, AppRoles.Manager, AppRoles.Cashier, AppRoles.Sales, AppRoles.CrmUser));

        options.AddPolicy(CrmFull, policy => policy.RequireRole(
            AppRoles.Administrator, AppRoles.Manager, AppRoles.Sales, AppRoles.CrmUser));

        options.AddPolicy(ReportsAccess, policy => policy.RequireRole(
            AppRoles.Administrator, AppRoles.Manager));

        options.AddPolicy(AdminOnly, policy => policy.RequireRole(AppRoles.Administrator));
    }
}

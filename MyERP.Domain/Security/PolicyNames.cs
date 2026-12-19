namespace MyERP.Domain.Security;

/// <summary>
/// Authorization policy names shared by the Web layer (where policies are
/// registered) and module/navigation metadata in Infrastructure.
/// </summary>
public static class PolicyNames
{
    public const string PosEnter = "POS.Enter";
    public const string PosManage = "POS.Manage";
    public const string CrmEnter = "CRM.Enter";
    public const string CrmFull = "CRM.Full";
    public const string ReportsAccess = "Reports.Access";
    public const string AdminOnly = "Admin.Only";
}

namespace MyERP.Domain.Security;

/// <summary>The five roles from Section 35 of the brief.</summary>
public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string Manager = "Manager";
    public const string Cashier = "Cashier";
    public const string Sales = "Sales";
    public const string CrmUser = "CRM User";

    public static readonly string[] All = { Administrator, Manager, Cashier, Sales, CrmUser };

    /// <summary>The roles that can work the CRM pipeline, share assignments, and see due follow-ups.</summary>
    public static readonly string[] CrmFull = { Administrator, Manager, Sales, CrmUser };
}

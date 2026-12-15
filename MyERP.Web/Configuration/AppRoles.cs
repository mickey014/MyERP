namespace MyERP.Web.Configuration;

/// <summary>The five roles. Mirrors MyERP.Domain.Security.AppRoles for Web code.</summary>
public static class AppRoles
{
    public const string Administrator = MyERP.Domain.Security.AppRoles.Administrator;
    public const string Manager = MyERP.Domain.Security.AppRoles.Manager;
    public const string Cashier = MyERP.Domain.Security.AppRoles.Cashier;
    public const string Sales = MyERP.Domain.Security.AppRoles.Sales;
    public const string CrmUser = MyERP.Domain.Security.AppRoles.CrmUser;

    public static readonly string[] All = MyERP.Domain.Security.AppRoles.All;
}

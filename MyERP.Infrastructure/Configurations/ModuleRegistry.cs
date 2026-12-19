using MyERP.Domain.Modules;
using MyERP.Domain.Security;

namespace MyERP.Infrastructure.Configurations;

public static class ModuleRegistry
{
    public static List<Module> GetModules()
    {
        return
        [
            new()
            {
                Title = "POS System",
                Description = "Manage point-of-sale transactions, products, payments, sales, customers, and inventory.",
                Icon = "fa-solid fa-cash-register",
                Url = "/POS",
                ButtonText = "Open POS",
                IsEnabled = true,
                ColorTheme = "primary",
                RequiredPolicy = PolicyNames.PosEnter,
                Features =
                [
                    "POS Terminal",
                    "Products",
                    "Sales",
                    "Payments",
                    "Inventory"
                ]
            },

            new()
            {
                Title = "CRM System",
                Description = "Manage customers, leads, opportunities, activities, follow-ups, and customer relationships.",
                Icon = "fa-solid fa-users",
                Url = "/CRM",
                ButtonText = "Open CRM",
                IsEnabled = true,
                ColorTheme = "success",
                RequiredPolicy = PolicyNames.CrmEnter,
                Features =
                [
                    "Customers",
                    "Leads",
                    "Opportunities",
                    "Activities",
                    "Follow-ups"
                ]
            },

            new()
            {
                Title = "Reports",
                Description = "Sales, inventory, pipeline, and customer reports with CSV export and print.",
                Icon = "fa-solid fa-chart-line",
                Url = "/Reports",
                ButtonText = "Open Reports",
                IsEnabled = true,
                ColorTheme = "primary",
                RequiredPolicy = PolicyNames.ReportsAccess,
                Features =
                [
                    "Sales",
                    "Inventory",
                    "Pipeline",
                    "Customers",
                    "CSV export"
                ]
            },

            new()
            {
                Title = "Administration",
                Description = "Manage who can sign in to MyERP, and what each person can do.",
                Icon = "fa-solid fa-user-shield",
                Url = "/Admin/Users",
                ButtonText = "Open Administration",
                IsEnabled = true,
                ColorTheme = "primary",
                RequiredPolicy = PolicyNames.AdminOnly,
                Features =
                [
                    "Users",
                    "Roles",
                    "Activate / deactivate",
                    "Password reset",
                    "Audit log"
                ]
            },

            new()
            {
                Title = "Inventory",
                Description = "Manage stock levels, warehouses, transfers, and inventory adjustments across branches.",
                Icon = "fa-solid fa-boxes-stacked",
                Url = "/Inventory",
                ButtonText = "Open Inventory",
                IsEnabled = false,
                Badge = "Coming Soon",
                ColorTheme = "secondary"
            },

            new()
            {
                Title = "Purchasing",
                Description = "Manage purchase orders, suppliers, and procurement workflows.",
                Icon = "fa-solid fa-cart-arrow-down",
                Url = "/Purchasing",
                ButtonText = "Open Purchasing",
                IsEnabled = false,
                Badge = "Coming Soon",
                ColorTheme = "secondary"
            },

            new()
            {
                Title = "Accounting",
                Description = "Manage ledgers, invoices, expenses, and financial reporting.",
                Icon = "fa-solid fa-file-invoice-dollar",
                Url = "/Accounting",
                ButtonText = "Open Accounting",
                Badge = "Coming Soon",
                IsEnabled = false,
                ColorTheme = "secondary"
            },

            new()
            {
                Title = "HR & Payroll",
                Description = "Manage employees, attendance, payroll, and benefits.",
                Icon = "fa-solid fa-id-badge",
                Url = "/HR",
                ButtonText = "Open HR",
                IsEnabled = false,
                Badge = "Coming Soon",
                ColorTheme = "secondary"
            }
        ];
    }
}

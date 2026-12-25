namespace MyERP.Web.Modules.CRM.ViewModels.Customers
{
    /// <summary>One row in the Customers table.</summary>
    public class CustomerItemViewModel
    {
        public int CustomerID { get; set; }
        public string CustomerCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? CompanyName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public bool IsActive { get; set; }
    }
}

namespace MyERP.Web.Modules.CRM.ViewModels.Customers
{
    /// <summary>The Customers list page.</summary>
    public class CustomerIndexViewModel
    {
        public string PageTitle => "Customers";

        public string PageDescription =>
            "Shared with POS — every sale and every CRM record points back to this one list.";

        public string? Search { get; set; }

        public IReadOnlyList<CustomerItemViewModel> Items { get; set; } = [];
    }
}

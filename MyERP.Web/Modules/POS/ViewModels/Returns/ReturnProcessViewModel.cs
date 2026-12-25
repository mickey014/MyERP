using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;

namespace MyERP.Web.Modules.POS.ViewModels.Returns
{
    /// <summary>
    /// The Return form. Posting it builds a ProcessReturnRequestDto; this class
    /// only carries what the page shows and what the user typed.
    /// </summary>
    public class ReturnProcessViewModel
    {
        public long SaleID { get; set; }

        public string InvoiceNumber { get; set; } = string.Empty;

        public string? CustomerName { get; set; }

        public DateTime SaleDate { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        /// <summary>Issued when the form is shown; reused if the same page is submitted twice.</summary>
        public Guid IdempotencyKey { get; set; }

        public List<ReturnProcessLineViewModel> Items { get; set; } = [];
    }

    public class ReturnProcessLineViewModel
    {
        public long SaleItemID { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal QuantitySold { get; set; }
        public decimal QuantityAlreadyReturned { get; set; }
        public decimal MaxReturnable => QuantitySold - QuantityAlreadyReturned;
        public decimal UnitPrice { get; set; }

        [MaxDecimalPlaces(0, ErrorMessage = "Return quantities must be whole numbers.")]
        public decimal QuantityToReturn { get; set; }
    }
}

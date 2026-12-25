using System.ComponentModel.DataAnnotations;
using MyERP.Domain.Common;
using MyERP.Domain.Enums;

namespace MyERP.Web.Modules.POS.ViewModels.Inventory
{
    /// <summary>
    /// Read side: what the Adjust Stock page displays. Posting the form sends
    /// a StockAdjustmentRequestDto (Application layer), not this class.
    /// </summary>
    public class StockAdjustmentFormViewModel
    {
        public int ProductID { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string SKU { get; set; } = string.Empty;

        public int CurrentQuantity { get; set; }

        [EnumDataType(typeof(StockAdjustmentMode))]
        public StockAdjustmentMode Mode { get; set; } = StockAdjustmentMode.Add;

        [Range(0, ValidationLimits.MaxQuantity, ErrorMessage = "Quantity must be between 0 and 1,000,000.")]
        public int Quantity { get; set; }

        [StringLength(300)]
        public string? Remarks { get; set; }

        /// <summary>
        /// One-time key issued when the page is shown, so submitting the same
        /// adjustment twice applies it only once.
        /// </summary>
        public Guid IdempotencyKey { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;
using MyERP.Domain.Enums;

namespace MyERP.Application.Dtos.Inventory
{
    /// <summary>Write side: how the user wants a stock count changed.</summary>
    public class StockAdjustmentRequestDto
    {
        [EnumDataType(typeof(StockAdjustmentMode))]
        public StockAdjustmentMode Mode { get; set; } = StockAdjustmentMode.Add;

        [Range(0, int.MaxValue, ErrorMessage = "Quantity must be zero or more.")]
        public int Quantity { get; set; }

        [StringLength(300)]
        public string? Remarks { get; set; }
    }
}

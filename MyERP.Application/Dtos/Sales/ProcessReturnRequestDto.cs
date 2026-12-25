using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;

namespace MyERP.Application.Dtos.Sales
{
    /// <summary>What the Return form posts.</summary>
    public class ProcessReturnRequestDto
    {
        public long SaleID { get; set; }

        public string? Reason { get; set; }

        public List<ReturnLineItemDto> Items { get; set; } = [];

        /// <summary>Generated once per return in the browser/form and reused on retries.</summary>
        public Guid IdempotencyKey { get; set; }
    }

    public class ReturnLineItemDto
    {
        public long SaleItemID { get; set; }

        [MaxDecimalPlaces(0, ErrorMessage = "Return quantities must be whole numbers.")]
        public decimal Quantity { get; set; }
    }
}

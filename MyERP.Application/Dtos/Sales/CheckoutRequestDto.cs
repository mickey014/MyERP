namespace MyERP.Application.Dtos.Sales
{
    /// <summary>
    /// What the Terminal's checkout endpoint receives. Prices are never trusted
    /// from the client — the handler re-reads each product's stored price.
    /// </summary>
    public class CheckoutRequestDto
    {
        public int? CustomerID { get; set; }

        public List<CheckoutLineItemDto> Items { get; set; } = [];

        public decimal DiscountAmount { get; set; }

        public decimal TaxAmount { get; set; }

        public List<CheckoutPaymentDto> Payments { get; set; } = [];

        /// <summary>Generated once per sale in the browser and reused on retries.</summary>
        public Guid IdempotencyKey { get; set; }
    }

    public class CheckoutLineItemDto
    {
        public int ProductID { get; set; }

        public decimal Quantity { get; set; }
    }

    public class CheckoutPaymentDto
    {
        public int PaymentMethodID { get; set; }

        public decimal Amount { get; set; }

        public string? ReferenceNumber { get; set; }
    }
}

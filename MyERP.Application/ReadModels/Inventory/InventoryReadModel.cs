namespace MyERP.Application.ReadModels.Inventory
{
    /// <summary>One product's stock row, as the Inventory screens need it.</summary>
    public class InventoryReadModel
    {
        public int ProductID { get; set; }
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? CategoryName { get; set; }
        public int QuantityOnHand { get; set; }
        public int ReservedQuantity { get; set; }
        public int ReorderLevel { get; set; }

        /// <summary>Null when the product has no stock row yet.</summary>
        public DateTime? UpdatedAt { get; set; }
    }
}

using MyERP.Application.Dtos.Inventory;
using MyERP.Application.ReadModels.Inventory;

namespace MyERP.Web.Modules.POS.ViewModels.Inventory
{
    /// <summary>
    /// The only place that builds inventory view models, from application read
    /// models or from a posted request DTO after an error.
    /// </summary>
    public static class InventoryViewModelMappings
    {
        public static InventoryRowViewModel ToRowViewModel(this InventoryReadModel inventory) => new()
        {
            ProductID = inventory.ProductID,
            SKU = inventory.SKU,
            Name = inventory.Name,
            CategoryName = inventory.CategoryName,
            QuantityOnHand = inventory.QuantityOnHand,
            ReservedQuantity = inventory.ReservedQuantity,
            ReorderLevel = inventory.ReorderLevel,
            UpdatedAt = inventory.UpdatedAt
        };

        public static InventoryIndexViewModel ToIndexViewModel(
            this IEnumerable<InventoryReadModel> inventory,
            string? search = null) => new()
        {
            Search = search,
            Items = inventory.Select(i => i.ToRowViewModel()).ToList()
        };

        public static StockAdjustmentFormViewModel ToFormViewModel(
            this InventoryReadModel inventory,
            Guid idempotencyKey,
            StockAdjustmentRequestDto? request = null) => new()
        {
            ProductID = inventory.ProductID,
            ProductName = inventory.Name,
            SKU = inventory.SKU,
            CurrentQuantity = inventory.QuantityOnHand,
            IdempotencyKey = idempotencyKey,
            Mode = request?.Mode ?? MyERP.Domain.Enums.StockAdjustmentMode.Add,
            Quantity = request?.Quantity ?? 0,
            Remarks = request?.Remarks
        };
    }
}

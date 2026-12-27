using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Inventory;
using MyERP.Application.Common;
using MyERP.Domain.Common;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class InventoryCommandHandlersTests
{
    private readonly IInventoryRepository _inventories = Substitute.For<IInventoryRepository>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IGenericRepository<InventoryTransaction> _transactions =
        Substitute.For<IGenericRepository<InventoryTransaction>>();
    private readonly InventoryCommandHandlers _handlers;

    public InventoryCommandHandlersTests()
    {
        _handlers = new InventoryCommandHandlers(_inventories, _products, _transactions);
    }

    private static Product ExistingProduct(int id = 1) =>
        Product.Create("SKU", null, "Tea", 1, null, 1m, 2m, 0).With("ProductID", id);

    private AdjustStockCommand Command(
        StockAdjustmentMode mode,
        int quantity,
        string? remarks = null,
        int productId = 1,
        string? createdBy = null) =>
        new(productId, mode, quantity, remarks, Guid.NewGuid(), createdBy);

    [Fact]
    public async Task MissingProduct_ReturnsNotFound()
    {
        _products.GetByIdAsync(1).Returns((Product?)null);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Add, 5), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _inventories.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Add_IncreasesStockAndWritesLedger()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Add, 5), default);

        Assert.True(result.Succeeded);
        Assert.Equal(5, inventory.QuantityOnHand);
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.Quantity == 5 && t.ProductID == 1));
        await _inventories.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Adjust_WithActor_StampsLedgerCreatedBy()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(
            Command(StockAdjustmentMode.Add, 5, createdBy: "stock-actor-1"),
            default);

        Assert.True(result.Succeeded);
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.CreatedBy == "stock-actor-1"));
    }

    [Fact]
    public async Task Remove_DecreasesStock()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(10);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Remove, 4), default);

        Assert.True(result.Succeeded);
        Assert.Equal(6, inventory.QuantityOnHand);
    }

    [Fact]
    public async Task Remove_BelowZero_ReturnsValidation()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(2);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Remove, 5), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _inventories.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Set_AdjustsToExactCount()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(5);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Set, 8), default);

        Assert.True(result.Succeeded);
        Assert.Equal(8, inventory.QuantityOnHand);
    }

    [Fact]
    public async Task MissingInventoryRow_IsCreatedOnFirstAdjustment()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns((Inventory?)null);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Add, 3), default);

        Assert.True(result.Succeeded);
        await _inventories.Received(1).AddAsync(
            Arg.Is<Inventory>(i => i.ProductID == 1 && i.QuantityOnHand == 3));
    }

    [Theory]
    [InlineData(StockAdjustmentMode.Add)]
    [InlineData(StockAdjustmentMode.Remove)]
    [InlineData(StockAdjustmentMode.Set)]
    public async Task QuantityAboveMaximum_ReturnsValidationAndDoesNotCommit(StockAdjustmentMode mode)
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(5);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(
            Command(mode, ValidationLimits.MaxQuantity + 1),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Quantity must be between 0 and 1,000,000.", result.Error);
        Assert.Equal(5, inventory.QuantityOnHand);
        await _inventories.DidNotReceive().CommitAsync();
        await _transactions.DidNotReceive().AddAsync(Arg.Any<InventoryTransaction>());
    }

    [Fact]
    public async Task Add_ResultingStockAboveMaximum_ReturnsValidationAndLeavesStockAlone()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(ValidationLimits.MaxQuantity);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Add, 1), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(ValidationLimits.MaxQuantity, inventory.QuantityOnHand);
        await _inventories.DidNotReceive().CommitAsync();
        await _transactions.DidNotReceive().AddAsync(Arg.Any<InventoryTransaction>());
    }

    [Fact]
    public async Task Adjust_ConcurrencyConflict_ReturnsConflictWithoutRetrying()
    {
        _products.GetByIdAsync(1).Returns(ExistingProduct());
        var inventory = Inventory.CreateForProduct(1);
        _inventories.GetByProductIdAsync(1, Arg.Any<CancellationToken>()).Returns(inventory);
        _inventories.CommitAsync().Returns<int>(_ => throw new ConcurrencyConflictException());

        var result = await _handlers.Handle(Command(StockAdjustmentMode.Set, 8), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        Assert.Equal("Stock changed while you were editing. Refresh and try again.", result.Error);
        await _inventories.Received(1).CommitAsync();
    }
}

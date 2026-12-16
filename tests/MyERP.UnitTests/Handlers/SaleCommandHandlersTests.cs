using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Dtos.Sales;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class SaleCommandHandlersTests
{
    private readonly ISaleRepository _sales = Substitute.For<ISaleRepository>();
    private readonly ISaleReturnRepository _returns = Substitute.For<ISaleReturnRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IGenericRepository<InventoryTransaction> _transactions =
        Substitute.For<IGenericRepository<InventoryTransaction>>();
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly SaleCommandHandlers _handlers;

    public SaleCommandHandlersTests()
    {
        _handlers = new SaleCommandHandlers(
            _sales,
            _returns,
            _customers,
            _transactions,
            new SaleDomainService(_products),
            new SaleReturnDomainService(_returns));
    }

    private static Product ProductWithStock(
        int id = 1, int stock = 10, decimal price = 10m, bool active = true)
    {
        var product = Product.Create(
            $"SKU-{id}", null, $"Product {id}", 1, null, 1m, price, 0, active)
            .With("ProductID", id);

        product.Inventory = Inventory.CreateFor(product);
        product.Inventory.ApplyDelta(stock);
        return product;
    }

    private static CheckoutRequestDto Checkout(
        decimal quantity = 2m, decimal payment = 100m, Guid? key = null) =>
        new()
        {
            IdempotencyKey = key ?? Guid.NewGuid(),
            Items = [new CheckoutLineItemDto { ProductID = 1, Quantity = quantity }],
            Payments = [new CheckoutPaymentDto { PaymentMethodID = 1, Amount = payment }]
        };

    private void ReturnProducts(params Product[] products)
    {
        _products.GetByIdsWithInventoryAsync(
                Arg.Any<IEnumerable<int>>(),
                Arg.Any<CancellationToken>())
            .Returns(products);
    }

    private static (Sale Sale, Product Product, SaleItem Item) BuildSale(
        decimal soldQuantity = 5m, int currentStock = 3)
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, 10m, 0)
            .With("ProductID", 1);
        product.Inventory = Inventory.CreateFor(product);
        product.Inventory.ApplyDelta(currentStock);

        var item = SaleItem.Create(product, soldQuantity).With("SaleItemID", 100L);
        item.Product = product;

        var sale = Sale.Create(null, null, 0m, 0m, [item], [Payment.Create(1, 1000m, null)])
            .With("SaleID", 10L);

        return (sale, product, item);
    }

    // ----------------------------- Checkout -----------------------------

    [Fact]
    public async Task Checkout_Success_SavesSaleAndRemovesStock()
    {
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(new CheckoutCommand(Checkout()), default);

        Assert.True(result.Succeeded);
        Assert.Equal(8, product.Inventory!.QuantityOnHand);
        await _sales.Received(1).AddAsync(Arg.Is<Sale>(s => s.SaleItems.Count == 1));
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.Quantity == -2));
        await _sales.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Checkout_WithCashier_StampsSaleAndLedgerWithCashierId()
    {
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(
            new CheckoutCommand(Checkout(), "cashier-1"),
            default);

        Assert.True(result.Succeeded);
        await _sales.Received(1).AddAsync(
            Arg.Is<Sale>(s => s.CashierUserID == "cashier-1"));
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.CreatedBy == "cashier-1"));
    }

    [Fact]
    public async Task Checkout_EmptyCart_ReturnsValidation()
    {
        var result = await _handlers.Handle(
            new CheckoutCommand(new CheckoutRequestDto
            {
                IdempotencyKey = Guid.NewGuid(),
                Items = []
            }),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_InsufficientStock_ReturnsValidation()
    {
        ReturnProducts(ProductWithStock(stock: 1));

        var result = await _handlers.Handle(new CheckoutCommand(Checkout(quantity: 2)), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    [Fact]
    public async Task Checkout_PaymentShortOfTotal_ReturnsValidation()
    {
        ReturnProducts(ProductWithStock(price: 10m));

        var result = await _handlers.Handle(
            new CheckoutCommand(Checkout(quantity: 2, payment: 10m)),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    // --------------------------- QuickAdd ------------------------------

    [Fact]
    public async Task QuickAddCustomer_Success_SavesCustomer()
    {
        var request = new QuickAddCustomerRequestDto
        {
            FirstName = "Jane",
            LastName = "Doe",
            IdempotencyKey = Guid.NewGuid()
        };

        var result = await _handlers.Handle(new QuickAddCustomerCommand(request), default);

        Assert.True(result.Succeeded);
        await _customers.Received(1).AddAsync(
            Arg.Is<Customer>(c => c.FirstName == "Jane" && c.LastName == "Doe"));
        await _customers.Received(1).CommitAsync();
    }

    [Fact]
    public async Task QuickAddCustomer_MissingName_ReturnsValidation()
    {
        var request = new QuickAddCustomerRequestDto
        {
            FirstName = "   ",
            LastName = "Doe",
            IdempotencyKey = Guid.NewGuid()
        };

        var result = await _handlers.Handle(new QuickAddCustomerCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    // ---------------------------- Returns ------------------------------

    private static ProcessReturnCommand Return(decimal quantity = 2m, long saleItemId = 100, long saleId = 10) =>
        new(new ProcessReturnRequestDto
        {
            SaleID = saleId,
            Reason = "damaged",
            IdempotencyKey = Guid.NewGuid(),
            Items = [new ReturnLineItemDto { SaleItemID = saleItemId, Quantity = quantity }]
        });

    [Fact]
    public async Task ProcessReturn_MissingSale_ReturnsNotFound()
    {
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns((Sale?)null);

        var result = await _handlers.Handle(Return(), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task ProcessReturn_Success_RestoresStockAndSavesReturn()
    {
        var (sale, product, _) = BuildSale();
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal>());

        var result = await _handlers.Handle(Return(quantity: 2), default);

        Assert.True(result.Succeeded);
        Assert.Equal(5, product.Inventory!.QuantityOnHand);
        await _returns.Received(1).AddAsync(
            Arg.Is<SaleReturn>(r => r.SaleID == 10 && r.TotalRefundAmount == 20m));
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.Quantity == 2));
        await _returns.Received(1).CommitAsync();
    }

    [Fact]
    public async Task ProcessReturn_WithActor_StampsReturnAndLedgerWithActorId()
    {
        var (sale, product, _) = BuildSale();
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal>());
        var request = new ProcessReturnRequestDto
        {
            SaleID = 10,
            Reason = "damaged",
            IdempotencyKey = Guid.NewGuid(),
            Items = [new ReturnLineItemDto { SaleItemID = 100, Quantity = 2m }]
        };

        var result = await _handlers.Handle(
            new ProcessReturnCommand(request, "returner-1"),
            default);

        Assert.True(result.Succeeded);
        await _returns.Received(1).AddAsync(
            Arg.Is<SaleReturn>(r => r.CreatedBy == "returner-1"));
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.CreatedBy == "returner-1"));
    }

    [Fact]
    public async Task ProcessReturn_TooMany_ReturnsValidation()
    {
        var (sale, _, _) = BuildSale(soldQuantity: 5);
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal>());

        var result = await _handlers.Handle(Return(quantity: 6), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    [Fact]
    public async Task ProcessReturn_VoidedSale_ReturnsConflict()
    {
        var (sale, _, _) = BuildSale();
        sale.Void();
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);

        var result = await _handlers.Handle(Return(), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
    }

    // ----------------------------- Void --------------------------------

    [Fact]
    public async Task VoidSale_MissingSale_ReturnsNotFound()
    {
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns((Sale?)null);

        var result = await _handlers.Handle(new VoidSaleCommand(10), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task VoidSale_Success_RestoresStock()
    {
        var (sale, product, _) = BuildSale(soldQuantity: 5, currentStock: 3);
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);

        var result = await _handlers.Handle(new VoidSaleCommand(10), default);

        Assert.True(result.Succeeded);
        Assert.Equal(SaleStatus.Voided, sale.Status);
        Assert.Equal(8, product.Inventory!.QuantityOnHand);
        await _sales.Received(1).UpdateAsync(sale);
        await _sales.Received(1).CommitAsync();
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.Quantity == 5));
    }

    [Fact]
    public async Task VoidSale_WithActor_StampsRestoreLedgerWithActorId()
    {
        var (sale, _, _) = BuildSale(soldQuantity: 5, currentStock: 3);
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);

        var result = await _handlers.Handle(
            new VoidSaleCommand(10, "voider-1"),
            default);

        Assert.True(result.Succeeded);
        await _transactions.Received(1).AddAsync(
            Arg.Is<InventoryTransaction>(t => t.Quantity == 5 && t.CreatedBy == "voider-1"));
    }

    [Fact]
    public async Task VoidSale_AlreadyVoided_ReturnsConflict()
    {
        var (sale, _, _) = BuildSale();
        sale.Void();
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);

        var result = await _handlers.Handle(new VoidSaleCommand(10), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
    }
}

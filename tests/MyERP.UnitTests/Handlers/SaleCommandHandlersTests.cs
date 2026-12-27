using NSubstitute;
using MyERP.Application.Abstractions;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Sales;
using MyERP.Application.Common;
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
    private readonly IPaymentMethodRepository _paymentMethods = Substitute.For<IPaymentMethodRepository>();
    private readonly IChangeTrackerResetter _changeTracker = Substitute.For<IChangeTrackerResetter>();
    private readonly SaleCommandHandlers _handlers;

    public SaleCommandHandlersTests()
    {
        _customers.IsActiveAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(true);
        _paymentMethods.AreAllActiveAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns(true);

        _handlers = new SaleCommandHandlers(
            _sales,
            _returns,
            _customers,
            _transactions,
            new SaleDomainService(_products, _customers, _paymentMethods, _returns),
            new SaleReturnDomainService(_returns),
            _changeTracker);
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
        decimal quantity = 2m, decimal payment = 100m, Guid? key = null, int? customerId = null) =>
        new()
        {
            IdempotencyKey = key ?? Guid.NewGuid(),
            CustomerID = customerId,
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

    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    [InlineData(1_000_001)]
    public async Task Checkout_InvalidQuantity_ReturnsValidationWithoutTouchingStock(decimal quantity)
    {
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(
            new CheckoutCommand(Checkout(quantity: quantity)),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(
            "Every quantity must be a whole number from 1 to 1,000,000.",
            result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().AddAsync(Arg.Any<Sale>());
        await _sales.DidNotReceive().CommitAsync();
        await _transactions.DidNotReceive().AddAsync(Arg.Any<InventoryTransaction>());
    }

    [Fact]
    public async Task Checkout_TooManyLines_ReturnsValidationWithoutTouchingStock()
    {
        var product = ProductWithStock();
        ReturnProducts(product);
        var request = Checkout();
        request.Items = Enumerable.Range(0, Sale.MaxLines + 1)
            .Select(_ => new CheckoutLineItemDto { ProductID = 1, Quantity = 1m })
            .ToList();

        var result = await _handlers.Handle(new CheckoutCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("A sale can have at most 200 lines.", result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_TooManyPayments_ReturnsValidationWithoutTouchingStock()
    {
        var product = ProductWithStock();
        ReturnProducts(product);
        var request = Checkout();
        request.Payments = Enumerable.Range(0, Sale.MaxPayments + 1)
            .Select(_ => new CheckoutPaymentDto { PaymentMethodID = 1, Amount = 1m })
            .ToList();

        var result = await _handlers.Handle(new CheckoutCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("A sale can have at most 20 payments.", result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    [InlineData(0.001, 0)]
    [InlineData(0, 0.001)]
    public async Task Checkout_InvalidDiscountOrTax_ReturnsValidation(
        decimal discount,
        decimal tax)
    {
        var product = ProductWithStock();
        ReturnProducts(product);
        var request = Checkout();
        request.DiscountAmount = discount;
        request.TaxAmount = tax;

        var result = await _handlers.Handle(new CheckoutCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(
            "Discount and tax must be amounts of zero or more, with at most 2 decimal places.",
            result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_DiscountGreaterThanSubtotal_ReturnsValidationWithoutTouchingStock()
    {
        var product = ProductWithStock(stock: 10, price: 10m);
        ReturnProducts(product);
        var request = Checkout(quantity: 1, payment: 100m);
        request.DiscountAmount = 11m;

        var result = await _handlers.Handle(new CheckoutCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("can't be more than the subtotal", result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(12.345)]
    public async Task Checkout_InvalidPaymentAmount_ReturnsValidation(decimal amount)
    {
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(
            new CheckoutCommand(Checkout(payment: amount)),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(
            "Each payment must be an amount of zero or more, with at most 2 decimal places.",
            result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_OverlongPaymentReference_ReturnsValidation()
    {
        var product = ProductWithStock();
        ReturnProducts(product);
        var request = Checkout();
        request.Payments[0].ReferenceNumber = new string('R', Payment.ReferenceMaxLength + 1);

        var result = await _handlers.Handle(new CheckoutCommand(request), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Payment reference numbers can be at most 100 characters.", result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_InactiveCustomer_ReturnsValidationWithoutTouchingStock()
    {
        _customers.IsActiveAsync(5, Arg.Any<CancellationToken>()).Returns(false);
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(
            new CheckoutCommand(Checkout(customerId: 5)),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(
            "That customer is no longer available. Pick another, or sell to a walk-in.",
            result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Checkout_InvalidPaymentMethod_ReturnsValidationWithoutTouchingStock()
    {
        _paymentMethods.AreAllActiveAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns(false);
        var product = ProductWithStock();
        ReturnProducts(product);

        var result = await _handlers.Handle(new CheckoutCommand(Checkout()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Choose a valid payment method for each payment.", result.Error);
        Assert.Equal(10, product.Inventory!.QuantityOnHand);
        await _sales.DidNotReceive().CommitAsync();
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

    [Fact]
    public async Task VoidSale_HasReturns_ReturnsConflictWithoutChangingStock()
    {
        var (sale, product, _) = BuildSale(soldQuantity: 5, currentStock: 3);
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>()).Returns(sale);
        _returns.HasReturnsAsync(10L, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handlers.Handle(new VoidSaleCommand(10), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        Assert.Contains("has returns", result.Error);
        Assert.Equal(SaleStatus.Completed, sale.Status);
        Assert.Equal(3, product.Inventory!.QuantityOnHand);
        await _transactions.DidNotReceive().AddAsync(Arg.Any<InventoryTransaction>());
        await _sales.DidNotReceive().CommitAsync();
    }

    // ------------------------ Concurrency retry -------------------------

    [Fact]
    public async Task Checkout_ConcurrencyConflict_RetriesAndSucceeds()
    {
        _products.GetByIdsWithInventoryAsync(
                Arg.Any<IEnumerable<int>>(),
                Arg.Any<CancellationToken>())
            .Returns(_ => [ProductWithStock()]);

        var commits = 0;
        _sales.CommitAsync().Returns(_ =>
        {
            commits++;
            if (commits == 1)
            {
                throw new ConcurrencyConflictException();
            }

            return 1;
        });

        var result = await _handlers.Handle(new CheckoutCommand(Checkout()), default);

        Assert.True(result.Succeeded);
        await _sales.Received(2).CommitAsync();
        _changeTracker.Received(1).ResetForRetry();
    }

    [Fact]
    public async Task Checkout_ConcurrencyConflictExhausted_ReturnsConflict()
    {
        ReturnProducts(ProductWithStock());
        _sales.CommitAsync().Returns<int>(_ => throw new ConcurrencyConflictException());

        var result = await _handlers.Handle(new CheckoutCommand(Checkout()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        Assert.Contains("Stock changed", result.Error);
        await _sales.Received(3).CommitAsync();
        _changeTracker.Received(2).ResetForRetry();
    }

    [Fact]
    public async Task ProcessReturn_ConcurrencyConflict_RetriesAndSucceeds()
    {
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>())
            .Returns(_ => BuildSale().Sale);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal>());

        var commits = 0;
        _returns.CommitAsync().Returns(_ =>
        {
            commits++;
            if (commits == 1)
            {
                throw new ConcurrencyConflictException();
            }

            return 1;
        });

        var result = await _handlers.Handle(Return(quantity: 2), default);

        Assert.True(result.Succeeded);
        await _returns.Received(2).CommitAsync();
        _changeTracker.Received(1).ResetForRetry();
    }

    [Fact]
    public async Task VoidSale_ConcurrencyConflict_RetriesAndSucceeds()
    {
        _sales.GetWithItemsAsync(10L, Arg.Any<CancellationToken>())
            .Returns(_ => BuildSale(soldQuantity: 5, currentStock: 3).Sale);

        var commits = 0;
        _sales.CommitAsync().Returns(_ =>
        {
            commits++;
            if (commits == 1)
            {
                throw new ConcurrencyConflictException();
            }

            return 1;
        });

        var result = await _handlers.Handle(new VoidSaleCommand(10), default);

        Assert.True(result.Succeeded);
        await _sales.Received(2).CommitAsync();
        _changeTracker.Received(1).ResetForRetry();
    }
}

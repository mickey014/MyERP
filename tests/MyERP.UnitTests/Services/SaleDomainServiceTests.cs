using NSubstitute;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Services;

public class SaleDomainServiceTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IPaymentMethodRepository _paymentMethods = Substitute.For<IPaymentMethodRepository>();
    private readonly ISaleReturnRepository _returns = Substitute.For<ISaleReturnRepository>();
    private readonly SaleDomainService _service;

    public SaleDomainServiceTests()
    {
        _service = new SaleDomainService(_products, _customers, _paymentMethods, _returns);
    }

    private static Product Product(int id, int stock, bool active = true, string name = "Tea")
    {
        var product = MyERP.Domain.Entities.Product.Create(
            $"SKU-{id}", null, name, 1, null, 1m, 10m, 0, active)
            .With("ProductID", id);

        product.Inventory = Inventory.CreateFor(product);
        product.Inventory.ApplyDelta(stock);
        return product;
    }

    private void ReturnProducts(params Product[] products)
    {
        _products.GetByIdsWithInventoryAsync(
                Arg.Any<IEnumerable<int>>(),
                Arg.Any<CancellationToken>())
            .Returns(products);
    }

    [Fact]
    public async Task EmptyCart_ThrowsValidation()
    {
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task NonPositiveQuantity_ThrowsValidation(decimal quantity)
    {
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(1, quantity)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task UnknownProduct_ThrowsValidation()
    {
        ReturnProducts();

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(99, 1)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task InactiveProduct_ThrowsValidation()
    {
        ReturnProducts(Product(1, stock: 5, active: false));

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(1, 1)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task InsufficientStock_ThrowsValidation()
    {
        ReturnProducts(Product(1, stock: 2));

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(1, 3)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Contains("only 2 left", exception.Message);
    }

    [Fact]
    public async Task SplitLinesForSameProduct_AreSummedBeforeStockCheck()
    {
        ReturnProducts(Product(1, stock: 5));

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(1, 3), (1, 3)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnoughStock_ReturnsProductsById()
    {
        var product = Product(1, stock: 5);
        ReturnProducts(product);

        var result = await _service.EnsureLinesAreSaleableAsync([(1, 2)]);

        Assert.True(result.ContainsKey(1));
        Assert.Same(product, result[1]);
    }

    [Fact]
    public async Task FractionalQuantity_ThrowsValidation()
    {
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync([(1, 1.5m)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Every quantity must be a whole number from 1 to 1,000,000.", exception.Message);
    }

    [Fact]
    public async Task TooManyLines_ThrowsValidation()
    {
        var lines = Enumerable.Range(0, Sale.MaxLines + 1)
            .Select(_ => (ProductId: 1, Quantity: 1m))
            .ToList();

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureLinesAreSaleableAsync(lines));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("A sale can have at most 200 lines.", exception.Message);
    }

    [Fact]
    public async Task EnsureCustomerIsActiveAsync_AllowsWalkIn()
    {
        await _service.EnsureCustomerIsActiveAsync(null);

        await _customers.DidNotReceive().IsActiveAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureCustomerIsActiveAsync_ActiveCustomer_Passes()
    {
        _customers.IsActiveAsync(5, Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureCustomerIsActiveAsync(5);
    }

    [Fact]
    public async Task EnsureCustomerIsActiveAsync_InactiveOrUnknownCustomer_ThrowsValidation()
    {
        _customers.IsActiveAsync(5, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureCustomerIsActiveAsync(5));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(
            "That customer is no longer available. Pick another, or sell to a walk-in.",
            exception.Message);
    }

    [Fact]
    public async Task EnsurePaymentMethodsAreActiveAsync_NoIds_DoesNothing()
    {
        await _service.EnsurePaymentMethodsAreActiveAsync([]);

        await _paymentMethods.DidNotReceive().AreAllActiveAsync(
            Arg.Any<IEnumerable<int>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsurePaymentMethodsAreActiveAsync_AllActive_Passes()
    {
        _paymentMethods.AreAllActiveAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns(true);

        await _service.EnsurePaymentMethodsAreActiveAsync([1, 2, 1]);
    }

    [Fact]
    public async Task EnsurePaymentMethodsAreActiveAsync_InactiveOrUnknownMethod_ThrowsValidation()
    {
        _paymentMethods.AreAllActiveAsync(Arg.Any<IEnumerable<int>>(), Arg.Any<CancellationToken>())
            .Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsurePaymentMethodsAreActiveAsync([1, 99]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Choose a valid payment method for each payment.", exception.Message);
    }

    [Fact]
    public async Task EnsureSaleCanBeVoidedAsync_NoReturns_Passes()
    {
        _returns.HasReturnsAsync(10L, Arg.Any<CancellationToken>()).Returns(false);
        var item = SaleItem.Create(Product(1, stock: 5), 1m);
        var sale = Sale.Create(null, null, 0m, 0m, [item], [Payment.Create(1, 100m, null)])
            .With("SaleID", 10L);

        await _service.EnsureSaleCanBeVoidedAsync(sale);
    }

    [Fact]
    public async Task EnsureSaleCanBeVoidedAsync_HasReturns_ThrowsConflict()
    {
        _returns.HasReturnsAsync(10L, Arg.Any<CancellationToken>()).Returns(true);
        var item = SaleItem.Create(Product(1, stock: 5), 1m);
        var sale = Sale.Create(null, null, 0m, 0m, [item], [Payment.Create(1, 100m, null)])
            .With("SaleID", 10L);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureSaleCanBeVoidedAsync(sale));

        Assert.Equal(ErrorKind.Conflict, exception.Kind);
        Assert.Contains("has returns", exception.Message);
    }
}

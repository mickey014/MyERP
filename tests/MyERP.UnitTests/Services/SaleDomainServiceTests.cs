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
    private readonly SaleDomainService _service;

    public SaleDomainServiceTests()
    {
        _service = new SaleDomainService(_products);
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
}

using NSubstitute;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.UnitTests.Services;

public class ProductDomainServiceTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly ProductDomainService _service;

    public ProductDomainServiceTests()
    {
        _service = new ProductDomainService(_products, _categories);
    }

    [Fact]
    public async Task EnsureSkuIsAvailable_DoesNotThrowWhenFree()
    {
        _products.ExistsBySkuAsync("SKU", null, Arg.Any<CancellationToken>()).Returns(false);

        await _service.EnsureSkuIsAvailableAsync("SKU");
    }

    [Fact]
    public async Task EnsureSkuIsAvailable_ThrowsConflictWhenTaken()
    {
        _products.ExistsBySkuAsync("SKU", null, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureSkuIsAvailableAsync("SKU"));

        Assert.Equal(ErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task EnsureBarcodeIsAvailable_BlankBarcodeSkipsRepository()
    {
        await _service.EnsureBarcodeIsAvailableAsync("   ");

        await _products.DidNotReceiveWithAnyArgs().ExistsByBarcodeAsync(default!, default, default);
    }

    [Fact]
    public async Task EnsureBarcodeIsAvailable_ThrowsConflictWhenTaken()
    {
        _products.ExistsByBarcodeAsync("123", null, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureBarcodeIsAvailableAsync("123"));

        Assert.Equal(ErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task EnsureCategoryExists_DoesNotThrowWhenPresent()
    {
        _categories.GetByIdAsync(3).Returns(Category.Create("Food", null));

        await _service.EnsureCategoryExistsAsync(3);
    }

    [Fact]
    public async Task EnsureCategoryExists_ThrowsValidationWhenMissing()
    {
        _categories.GetByIdAsync(3).Returns((Category?)null);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureCategoryExistsAsync(3));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }
}

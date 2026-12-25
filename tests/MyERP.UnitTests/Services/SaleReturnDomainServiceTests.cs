using NSubstitute;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Services;

public class SaleReturnDomainServiceTests
{
    private readonly ISaleReturnRepository _returns = Substitute.For<ISaleReturnRepository>();
    private readonly SaleReturnDomainService _service;

    public SaleReturnDomainServiceTests()
    {
        _service = new SaleReturnDomainService(_returns);
    }

    private static (Sale Sale, SaleItem Item) BuildSale(decimal quantity = 5, long saleItemId = 1)
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, 10m, 0)
            .With("ProductID", 1);

        var item = SaleItem.Create(product, quantity).With("SaleItemID", saleItemId);
        item.Product = product;

        var sale = Sale.Create(null, null, 0m, 0m, [item], [Payment.Create(1, 1000m, null)])
            .With("SaleID", 10L);

        return (sale, item);
    }

    [Fact]
    public async Task VoidedSale_ThrowsConflict()
    {
        var (sale, _) = BuildSale();
        sale.Void();

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureQuantitiesAreReturnableAsync(sale, [(1, 1)]));

        Assert.Equal(ErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task NoPositiveLines_ThrowsValidation()
    {
        var (sale, _) = BuildSale();

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureQuantitiesAreReturnableAsync(sale, [(1, 0)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task LineNotOnSale_ThrowsValidation()
    {
        var (sale, _) = BuildSale();

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureQuantitiesAreReturnableAsync(sale, [(999, 1)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task QuantityBeyondSold_ThrowsValidation()
    {
        var (sale, _) = BuildSale(quantity: 5);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal>());

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureQuantitiesAreReturnableAsync(sale, [(1, 6)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task AlreadyReturnedQuantity_ReducesWhatIsReturnable()
    {
        var (sale, _) = BuildSale(quantity: 5);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal> { [1] = 3 });

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureQuantitiesAreReturnableAsync(sale, [(1, 3)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task ValidReturn_ReturnsApprovedQuantities()
    {
        var (sale, _) = BuildSale(quantity: 5);
        _returns.GetReturnedQuantitiesAsync(10L, Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, decimal> { [1] = 2 });

        var approved = await _service.EnsureQuantitiesAreReturnableAsync(sale, [(1, 3)]);

        Assert.Equal(3m, approved[1]);
    }
}

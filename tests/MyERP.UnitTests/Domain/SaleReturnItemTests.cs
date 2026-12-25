using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class SaleReturnItemTests
{
    private static SaleItem SaleItem(decimal price = 10m, decimal quantity = 3)
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, price, 0)
            .With("ProductID", 1);

        return MyERP.Domain.Entities.SaleItem.Create(product, quantity).With("SaleItemID", 77L);
    }

    [Fact]
    public void Create_UsesPriceActuallySoldAt()
    {
        var saleItem = SaleItem(12.5m, 3);

        var returnItem = SaleReturnItem.Create(saleItem, 2);

        Assert.Equal(77L, returnItem.SaleItemID);
        Assert.Equal(2, returnItem.Quantity);
        Assert.Equal(25m, returnItem.RefundAmount);
    }

    [Fact]
    public void Create_NullSaleItem_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() => SaleReturnItem.Create(null!, 1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveQuantity_ThrowsValidation(decimal quantity)
    {
        var exception = Assert.Throws<DomainException>(
            () => SaleReturnItem.Create(SaleItem(), quantity));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_FractionalQuantity_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(
            () => SaleReturnItem.Create(SaleItem(), 1.5m));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Return quantities must be whole numbers.", exception.Message);
    }
}

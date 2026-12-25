using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class SaleItemTests
{
    private static Product NewProduct(decimal price = 10m) =>
        Product.Create("SKU", null, "Tea", 1, null, 1m, price, 0)
            .With("ProductID", 5);

    [Fact]
    public void Create_UsesStoredProductPrice()
    {
        var product = NewProduct(12.5m);

        var item = SaleItem.Create(product, 4);

        Assert.Equal(5, item.ProductID);
        Assert.Equal(4, item.Quantity);
        Assert.Equal(12.5m, item.UnitPrice);
        Assert.Equal(50m, item.LineTotal);
    }

    [Fact]
    public void Create_NullProduct_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() => SaleItem.Create(null!, 1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_NonPositiveQuantity_ThrowsValidation(decimal quantity)
    {
        var exception = Assert.Throws<DomainException>(() => SaleItem.Create(NewProduct(), quantity));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }
}

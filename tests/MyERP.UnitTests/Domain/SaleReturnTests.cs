using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class SaleReturnTests
{
    private static SaleItem SaleItem(decimal price = 10m, decimal quantity = 5, long id = 1)
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, price, 0)
            .With("ProductID", 1);

        return MyERP.Domain.Entities.SaleItem.Create(product, quantity).With("SaleItemID", id);
    }

    [Fact]
    public void Create_SumsRefundAndTrimsReason()
    {
        var first = SaleReturnItem.Create(SaleItem(10m, 5, 1), 2);
        var second = SaleReturnItem.Create(SaleItem(4m, 5, 2), 3);

        var saleReturn = SaleReturn.Create(9, "  damaged  ", "cashier", [first, second]);

        Assert.Equal(9, saleReturn.SaleID);
        Assert.Equal("damaged", saleReturn.Reason);
        Assert.Equal(32m, saleReturn.TotalRefundAmount);
        Assert.Equal(2, saleReturn.SaleReturnItems.Count);
    }

    [Fact]
    public void Create_BlankReason_BecomesNull()
    {
        var item = SaleReturnItem.Create(SaleItem(), 1);

        var saleReturn = SaleReturn.Create(1, "   ", null, [item]);

        Assert.Null(saleReturn.Reason);
    }

    [Fact]
    public void Create_NoLines_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() => SaleReturn.Create(1, null, null, []));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_StoresIdempotencyKey()
    {
        var key = Guid.NewGuid();
        var item = SaleReturnItem.Create(SaleItem(), 1);

        var saleReturn = SaleReturn.Create(1, null, null, [item], key);

        Assert.Equal(key, saleReturn.IdempotencyKey);
    }
}

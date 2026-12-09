using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class SaleTests
{
    private static Product Product(decimal price = 10m, int id = 1) =>
        MyERP.Domain.Entities.Product.Create("SKU", null, "Tea", 1, null, 1m, price, 0)
            .With("ProductID", id);

    private static Payment Payment(decimal amount) =>
        MyERP.Domain.Entities.Payment.Create(1, amount, null);

    [Fact]
    public void Create_ComputesTotalsAndDefaultsToCompleted()
    {
        var items = new[]
        {
            SaleItem.Create(Product(10m, 1), 2),
            SaleItem.Create(Product(5m, 2), 1)
        };

        var sale = Sale.Create(null, null, 3m, 2m, items, [Payment(100m)]);

        Assert.Equal(25m, sale.SubTotal);
        Assert.Equal(24m, sale.TotalAmount);
        Assert.Equal(3m, sale.DiscountAmount);
        Assert.Equal(2m, sale.TaxAmount);
        Assert.Equal(SaleStatus.Completed, sale.Status);
        Assert.Equal(2, sale.SaleItems.Count);
        Assert.StartsWith("INV-", sale.InvoiceNumber);
    }

    [Fact]
    public void Create_TotalNeverGoesBelowZero()
    {
        var items = new[] { SaleItem.Create(Product(10m), 1) };

        var sale = Sale.Create(null, null, 100m, 0m, items, [Payment(1m)]);

        Assert.Equal(0m, sale.TotalAmount);
    }

    [Fact]
    public void Create_EmptyCart_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(
            () => Sale.Create(null, null, 0m, 0m, [], [Payment(10m)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_NegativeDiscountOrTax_ThrowsValidation()
    {
        var items = new[] { SaleItem.Create(Product(), 1) };

        Assert.Throws<DomainException>(() => Sale.Create(null, null, -1m, 0m, items, [Payment(10m)]));
        Assert.Throws<DomainException>(() => Sale.Create(null, null, 0m, -1m, items, [Payment(10m)]));
    }

    [Fact]
    public void Create_NoPayments_ThrowsValidation()
    {
        var items = new[] { SaleItem.Create(Product(), 1) };

        var exception = Assert.Throws<DomainException>(
            () => Sale.Create(null, null, 0m, 0m, items, []));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_PaymentShortOfTotal_ThrowsValidation()
    {
        var items = new[] { SaleItem.Create(Product(10m), 3) };

        var exception = Assert.Throws<DomainException>(
            () => Sale.Create(null, null, 0m, 0m, items, [Payment(20m)]));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_UsesSuppliedInvoiceNumber()
    {
        var items = new[] { SaleItem.Create(Product(), 1) };

        var sale = Sale.Create(null, null, 0m, 0m, items, [Payment(10m)], invoiceNumber: "  INV-MANUAL  ");

        Assert.Equal("INV-MANUAL", sale.InvoiceNumber);
    }

    [Fact]
    public void Create_StoresIdempotencyKey()
    {
        var key = Guid.NewGuid();
        var items = new[] { SaleItem.Create(Product(), 1) };

        var sale = Sale.Create(null, null, 0m, 0m, items, [Payment(10m)], key);

        Assert.Equal(key, sale.IdempotencyKey);
    }

    [Fact]
    public void Void_MarksVoidedOnce_ThenConflicts()
    {
        var items = new[] { SaleItem.Create(Product(), 1) };
        var sale = Sale.Create(null, null, 0m, 0m, items, [Payment(10m)]);

        sale.Void();
        Assert.Equal(SaleStatus.Voided, sale.Status);

        var exception = Assert.Throws<DomainException>(() => sale.Void());
        Assert.Equal(ErrorKind.Conflict, exception.Kind);
    }
}

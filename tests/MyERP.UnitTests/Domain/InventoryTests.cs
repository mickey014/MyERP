using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Domain;

public class InventoryTests
{
    [Fact]
    public void CreateFor_StartsAtZeroAndCopiesProductId()
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, 2m, 0)
            .With("ProductID", 7);

        var inventory = Inventory.CreateFor(product);

        Assert.Equal(7, inventory.ProductID);
        Assert.Equal(0, inventory.QuantityOnHand);
        Assert.Equal(0, inventory.ReservedQuantity);
    }

    [Fact]
    public void ApplyDelta_AddsAndRemoves()
    {
        var inventory = Inventory.CreateForProduct(1);

        inventory.ApplyDelta(10);
        inventory.ApplyDelta(-3);

        Assert.Equal(7, inventory.QuantityOnHand);
    }

    [Fact]
    public void ApplyDelta_BelowZero_ThrowsValidation()
    {
        var inventory = Inventory.CreateForProduct(1);
        inventory.ApplyDelta(2);

        var exception = Assert.Throws<DomainException>(() => inventory.ApplyDelta(-3));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void SetQuantity_OverridesCount()
    {
        var inventory = Inventory.CreateForProduct(1);

        inventory.SetQuantity(42);

        Assert.Equal(42, inventory.QuantityOnHand);
    }

    [Fact]
    public void SetQuantity_Negative_ThrowsValidation()
    {
        var inventory = Inventory.CreateForProduct(1);

        var exception = Assert.Throws<DomainException>(() => inventory.SetQuantity(-1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }
}

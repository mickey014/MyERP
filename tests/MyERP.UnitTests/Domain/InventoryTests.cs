using MyERP.Domain.Common;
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

    [Fact]
    public void SetQuantity_AboveTheLimit_ThrowsValidation()
    {
        var inventory = Inventory.CreateForProduct(1);

        var exception = Assert.Throws<DomainException>(
            () => inventory.SetQuantity(ValidationLimits.MaxQuantity + 1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Quantity must be between 0 and 1,000,000.", exception.Message);
    }

    [Fact]
    public void ApplyDelta_AboveTheLimit_ThrowsAndLeavesStockAlone()
    {
        var inventory = Inventory.CreateForProduct(1);
        inventory.SetQuantity(ValidationLimits.MaxQuantity);

        var exception = Assert.Throws<DomainException>(() => inventory.ApplyDelta(1));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal(ValidationLimits.MaxQuantity, inventory.QuantityOnHand);
    }

    [Fact]
    public void EnsureQuantityIsValid_RejectsNegativeAndTooLarge()
    {
        Inventory.EnsureQuantityIsValid(0);
        Inventory.EnsureQuantityIsValid(ValidationLimits.MaxQuantity);

        Assert.Throws<DomainException>(() => Inventory.EnsureQuantityIsValid(-1));
        Assert.Throws<DomainException>(
            () => Inventory.EnsureQuantityIsValid(ValidationLimits.MaxQuantity + 1));
    }
}

using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class ProductTests
{
    private static Product NewProduct() =>
        Product.Create("SKU-1", "123", "Coffee", 1, "Hot", 10m, 20m, 5);

    [Fact]
    public void Create_MapsAndTrimsValues()
    {
        var product = Product.Create(
            "  SKU-1  ", "  123  ", "  Coffee  ", 3, "  Hot  ", 10m, 20m, 4);

        Assert.Equal("SKU-1", product.SKU);
        Assert.Equal("123", product.Barcode);
        Assert.Equal("Coffee", product.Name);
        Assert.Equal("Hot", product.Description);
        Assert.Equal(3, product.CategoryID);
        Assert.Equal(10m, product.CostPrice);
        Assert.Equal(20m, product.SellingPrice);
        Assert.Equal(4, product.ReorderLevel);
        Assert.True(product.IsActive);
    }

    [Fact]
    public void Create_BlankBarcodeAndDescription_BecomeNull()
    {
        var product = Product.Create("SKU-2", "   ", "Tea", 1, "  ", 1m, 2m, 0);

        Assert.Null(product.Barcode);
        Assert.Null(product.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptySku_ThrowsValidation(string sku)
    {
        var exception = Assert.Throws<DomainException>(
            () => Product.Create(sku, null, "Tea", 1, null, 1m, 2m, 0));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_InvalidFields_ThrowValidation()
    {
        Assert.Throws<DomainException>(() =>
            Product.Create(new string('a', Product.SkuMaxLength + 1), null, "Tea", 1, null, 1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", new string('a', Product.BarcodeMaxLength + 1), "Tea", 1, null, 1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "", 1, null, 1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, new string('a', Product.NameMaxLength + 1), 1, null, 1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 0, null, 1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 1, null, -1m, 2m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 1, null, 1m, -1m, 0));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 1, null, 1m, 2m, Product.MaxReorderLevel + 1));

        Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 1, null, 1m, 2m, -1));
    }

    [Fact]
    public void Create_DescriptionTooLong_ThrowsValidation()
    {
        var description = new string('a', Product.DescriptionMaxLength + 1);

        var exception = Assert.Throws<DomainException>(
            () => Product.Create("SKU", null, "Tea", 1, description, 1m, 2m, 0));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_ReplacesValuesAndActiveFlag()
    {
        var product = NewProduct();

        product.Update("SKU-9", null, "Green Tea", 2, null, 3m, 4m, 1, false);

        Assert.Equal("SKU-9", product.SKU);
        Assert.Null(product.Barcode);
        Assert.Equal("Green Tea", product.Name);
        Assert.Equal(2, product.CategoryID);
        Assert.Equal(3m, product.CostPrice);
        Assert.Equal(4m, product.SellingPrice);
        Assert.Equal(1, product.ReorderLevel);
        Assert.False(product.IsActive);
    }

    [Fact]
    public void DeactivateAndActivate_ToggleFlag()
    {
        var product = NewProduct();

        product.Deactivate();
        Assert.False(product.IsActive);

        product.Activate();
        Assert.True(product.IsActive);
    }

    [Theory]
    [InlineData(1.234, 2)]
    [InlineData(1, 2.345)]
    public void Create_PriceWithMoreThanTwoDecimals_ThrowsValidation(decimal cost, decimal selling)
    {
        var exception = Assert.Throws<DomainException>(() =>
            Product.Create("SKU", null, "Tea", 1, null, cost, selling, 0));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Use at most 2 decimal places.", exception.Message);
    }

    [Fact]
    public void Update_PriceWithMoreThanTwoDecimals_ThrowsAndLeavesProductAlone()
    {
        var product = NewProduct();

        Assert.Throws<DomainException>(() =>
            product.Update("SKU-9", null, "Green Tea", 2, null, 3.456m, 4m, 1, false));
        Assert.Throws<DomainException>(() =>
            product.Update("SKU-9", null, "Green Tea", 2, null, 3m, 4.567m, 1, false));

        Assert.Equal("SKU-1", product.SKU);
        Assert.Equal(10m, product.CostPrice);
        Assert.Equal(20m, product.SellingPrice);
        Assert.True(product.IsActive);
    }
}

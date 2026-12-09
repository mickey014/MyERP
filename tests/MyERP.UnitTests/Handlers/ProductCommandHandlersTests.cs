using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Products;
using MyERP.Application.Dtos.Products;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class ProductCommandHandlersTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly ProductCommandHandlers _handlers;

    public ProductCommandHandlersTests()
    {
        _handlers = new ProductCommandHandlers(
            _products,
            new ProductDomainService(_products, _categories));
    }

    private static ProductRequestDto Request(
        string sku = "SKU-1",
        string? barcode = null,
        string name = "Tea",
        int categoryId = 1) =>
        new()
        {
            SKU = sku,
            Barcode = barcode,
            Name = name,
            CategoryID = categoryId,
            CostPrice = 1m,
            SellingPrice = 2m,
            ReorderLevel = 0,
            IsActive = true
        };

    private void SkuIsFree()
    {
        _products.ExistsBySkuAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(false);
        _products.ExistsByBarcodeAsync(Arg.Any<string>(), Arg.Any<int?>(), Arg.Any<CancellationToken>())
            .Returns(false);
    }

    [Fact]
    public async Task Create_Success_AddsProductWithInventory()
    {
        SkuIsFree();
        _categories.GetByIdAsync(1).Returns(Category.Create("Food", null));

        var result = await _handlers.Handle(
            new CreateProductCommand(Request(), Guid.NewGuid()), default);

        Assert.True(result.Succeeded);
        await _products.Received(1).AddAsync(Arg.Is<Product>(p =>
            p.Name == "Tea" && p.Inventory != null));
        await _products.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_DuplicateSku_ReturnsConflict()
    {
        _products.ExistsBySkuAsync("SKU-1", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handlers.Handle(
            new CreateProductCommand(Request(), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        await _products.DidNotReceive().AddAsync(Arg.Any<Product>());
    }

    [Fact]
    public async Task Create_DuplicateBarcode_ReturnsConflict()
    {
        _products.ExistsBySkuAsync("SKU-1", null, Arg.Any<CancellationToken>()).Returns(false);
        _products.ExistsByBarcodeAsync("123", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handlers.Handle(
            new CreateProductCommand(Request(barcode: "123"), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
    }

    [Fact]
    public async Task Create_MissingCategory_ReturnsValidation()
    {
        SkuIsFree();
        _categories.GetByIdAsync(1).Returns((Category?)null);

        var result = await _handlers.Handle(
            new CreateProductCommand(Request(), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
    }

    [Fact]
    public async Task Update_MissingProduct_ReturnsNotFound()
    {
        _products.GetByIdAsync(5).Returns((Product?)null);

        var result = await _handlers.Handle(new UpdateProductCommand(5, Request()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task Update_Success_UpdatesAndCommits()
    {
        var product = Product.Create("SKU-1", null, "Tea", 1, null, 1m, 2m, 0)
            .With("ProductID", 5);
        _products.GetByIdAsync(5).Returns(product);
        SkuIsFree();
        _categories.GetByIdAsync(2).Returns(Category.Create("Food", null));

        var result = await _handlers.Handle(
            new UpdateProductCommand(5, Request("SKU-2", name: "Green Tea", categoryId: 2)),
            default);

        Assert.True(result.Succeeded);
        Assert.Equal("SKU-2", product.SKU);
        Assert.Equal("Green Tea", product.Name);
        await _products.Received(1).UpdateAsync(product);
        await _products.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Deactivate_And_Activate_ToggleFlag()
    {
        var product = Product.Create("SKU", null, "Tea", 1, null, 1m, 2m, 0)
            .With("ProductID", 5);
        _products.GetByIdAsync(5).Returns(product);

        Assert.True((await _handlers.Handle(new DeactivateProductCommand(5), default)).Succeeded);
        Assert.False(product.IsActive);

        Assert.True((await _handlers.Handle(new ActivateProductCommand(5), default)).Succeeded);
        Assert.True(product.IsActive);
    }

    [Fact]
    public async Task Deactivate_And_Activate_ReturnNotFoundWhenMissing()
    {
        _products.GetByIdAsync(9).Returns((Product?)null);

        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new DeactivateProductCommand(9), default)).Kind);
        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new ActivateProductCommand(9), default)).Kind);
    }
}

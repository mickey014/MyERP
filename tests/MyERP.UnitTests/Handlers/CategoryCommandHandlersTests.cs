using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Categories;
using MyERP.Application.Dtos.Categories;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class CategoryCommandHandlersTests
{
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly CategoryCommandHandlers _handlers;

    public CategoryCommandHandlersTests()
    {
        _handlers = new CategoryCommandHandlers(_categories, new CategoryDomainService(_categories));
    }

    private static CategoryRequestDto Request(string name = "Food", string? description = null) =>
        new() { Name = name, Description = description };

    [Fact]
    public async Task Create_Success_AddsAndCommits()
    {
        _categories.ExistsByNameAsync("Food", null, Arg.Any<CancellationToken>()).Returns(false);

        var result = await _handlers.Handle(
            new CreateCategoryCommand(Request(), Guid.NewGuid()), default);

        Assert.True(result.Succeeded);
        await _categories.Received(1).AddAsync(Arg.Is<Category>(c => c.Name == "Food"));
        await _categories.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_DuplicateName_ReturnsConflictAndDoesNotSave()
    {
        _categories.ExistsByNameAsync("Food", null, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handlers.Handle(
            new CreateCategoryCommand(Request(), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        await _categories.DidNotReceive().AddAsync(Arg.Any<Category>());
    }

    [Fact]
    public async Task Create_InvalidName_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateCategoryCommand(Request("   "), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _categories.DidNotReceive().AddAsync(Arg.Any<Category>());
    }

    [Fact]
    public async Task Update_MissingCategory_ReturnsNotFound()
    {
        _categories.GetByIdAsync(5).Returns((Category?)null);

        var result = await _handlers.Handle(new UpdateCategoryCommand(5, Request()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task Update_Success_UpdatesAndCommits()
    {
        var category = Category.Create("Old", null).With("CategoryID", 5);
        _categories.GetByIdAsync(5).Returns(category);
        _categories.ExistsByNameAsync("New", 5, Arg.Any<CancellationToken>()).Returns(false);

        var result = await _handlers.Handle(new UpdateCategoryCommand(5, Request("New")), default);

        Assert.True(result.Succeeded);
        Assert.Equal("New", category.Name);
        await _categories.Received(1).UpdateAsync(category);
        await _categories.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_DuplicateName_ReturnsConflict()
    {
        var category = Category.Create("Old", null).With("CategoryID", 5);
        _categories.GetByIdAsync(5).Returns(category);
        _categories.ExistsByNameAsync("Taken", 5, Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handlers.Handle(new UpdateCategoryCommand(5, Request("Taken")), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Conflict, result.Kind);
        await _categories.DidNotReceive().UpdateAsync(Arg.Any<Category>());
    }

    [Fact]
    public async Task Deactivate_And_Activate_ToggleFlag()
    {
        var category = Category.Create("Food", null).With("CategoryID", 5);
        _categories.GetByIdAsync(5).Returns(category);

        var deactivated = await _handlers.Handle(new DeactivateCategoryCommand(5), default);
        Assert.True(deactivated.Succeeded);
        Assert.False(category.IsActive);

        var activated = await _handlers.Handle(new ActivateCategoryCommand(5), default);
        Assert.True(activated.Succeeded);
        Assert.True(category.IsActive);
    }

    [Fact]
    public async Task Deactivate_And_Activate_ReturnNotFoundWhenMissing()
    {
        _categories.GetByIdAsync(9).Returns((Category?)null);

        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new DeactivateCategoryCommand(9), default)).Kind);
        Assert.Equal(ErrorKind.NotFound,
            (await _handlers.Handle(new ActivateCategoryCommand(9), default)).Kind);
    }
}

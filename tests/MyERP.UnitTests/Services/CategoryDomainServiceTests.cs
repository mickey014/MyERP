using NSubstitute;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.UnitTests.Services;

public class CategoryDomainServiceTests
{
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly CategoryDomainService _service;

    public CategoryDomainServiceTests()
    {
        _service = new CategoryDomainService(_categories);
    }

    [Fact]
    public async Task EnsureNameIsAvailable_DoesNotThrowWhenFree()
    {
        _categories.ExistsByNameAsync("Food", null, Arg.Any<CancellationToken>()).Returns(false);

        await _service.EnsureNameIsAvailableAsync("Food");
    }

    [Fact]
    public async Task EnsureNameIsAvailable_ThrowsConflictWhenTaken()
    {
        _categories.ExistsByNameAsync("Food", null, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureNameIsAvailableAsync("Food"));

        Assert.Equal(ErrorKind.Conflict, exception.Kind);
    }

    [Fact]
    public async Task EnsureNameIsAvailable_PassesExcludedIdToRepository()
    {
        _categories.ExistsByNameAsync("Food", 7, Arg.Any<CancellationToken>()).Returns(false);

        await _service.EnsureNameIsAvailableAsync("Food", excludeCategoryId: 7);

        await _categories.Received(1).ExistsByNameAsync("Food", 7, Arg.Any<CancellationToken>());
    }
}

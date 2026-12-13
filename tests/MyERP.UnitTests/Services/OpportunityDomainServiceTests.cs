using NSubstitute;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.UnitTests.Services;

public class OpportunityDomainServiceTests
{
    private readonly IOpportunityRepository _opportunities = Substitute.For<IOpportunityRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly OpportunityDomainService _service;

    public OpportunityDomainServiceTests()
    {
        _service = new OpportunityDomainService(_opportunities, _customers);
    }

    [Fact]
    public async Task EnsureStageExists_DoesNotThrowWhenPresent()
    {
        _opportunities.StageExistsAsync(3, Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureStageExistsAsync(3);
    }

    [Fact]
    public async Task EnsureStageExists_ThrowsValidationWhenMissing()
    {
        _opportunities.StageExistsAsync(99, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureStageExistsAsync(99));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureCustomerExists_DoesNotThrowWhenPresent()
    {
        _customers.ExistsAsync(7, Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureCustomerExistsAsync(7);
    }

    [Fact]
    public async Task EnsureCustomerExists_ThrowsValidationWhenMissing()
    {
        _customers.ExistsAsync(99, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureCustomerExistsAsync(99));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }
}

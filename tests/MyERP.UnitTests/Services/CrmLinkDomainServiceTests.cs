using NSubstitute;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.UnitTests.Services;

public class CrmLinkDomainServiceTests
{
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();
    private readonly IOpportunityRepository _opportunities = Substitute.For<IOpportunityRepository>();
    private readonly CrmLinkDomainService _service;

    public CrmLinkDomainServiceTests()
    {
        _service = new CrmLinkDomainService(_customers, _leads, _opportunities);
    }

    [Fact]
    public async Task EnsureValidLink_WithoutAnyLink_ThrowsValidation()
    {
        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(null, null, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_UnknownCustomer_ThrowsValidation()
    {
        _customers.ExistsAsync(9, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(9, null, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_UnknownLead_ThrowsValidation()
    {
        _leads.LeadExistsAsync(9, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(null, 9, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_UnknownOpportunity_ThrowsValidation()
    {
        _opportunities.OpportunityExistsAsync(9, Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(null, null, 9));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_LeadBelongingElsewhere_ThrowsValidation()
    {
        _customers.ExistsAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        _leads.LeadExistsAsync(2, Arg.Any<CancellationToken>()).Returns(true);
        _leads.FindCustomerIdAsync(2, Arg.Any<CancellationToken>()).Returns(7);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(1, 2, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_OpportunityBelongingElsewhere_ThrowsValidation()
    {
        _customers.ExistsAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        _opportunities.OpportunityExistsAsync(3, Arg.Any<CancellationToken>()).Returns(true);
        _opportunities.FindCustomerIdAsync(3, Arg.Any<CancellationToken>()).Returns(7);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidLinkAsync(1, null, 3));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public async Task EnsureValidLink_ConsistentCustomerAndLead_Passes()
    {
        _customers.ExistsAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        _leads.LeadExistsAsync(2, Arg.Any<CancellationToken>()).Returns(true);
        _leads.FindCustomerIdAsync(2, Arg.Any<CancellationToken>()).Returns(1);

        await _service.EnsureValidLinkAsync(1, 2, null);
    }

    [Fact]
    public async Task EnsureValidLink_LeadWithoutACustomerAndNoOtherLink_Passes()
    {
        _leads.LeadExistsAsync(2, Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureValidLinkAsync(null, 2, null);

        await _leads.DidNotReceive().FindCustomerIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveCustomerId_ReturnsTheChosenCustomer()
    {
        var customerId = await _service.ResolveCustomerIdAsync(5, 2, 3);

        Assert.Equal(5, customerId);
    }

    [Fact]
    public async Task ResolveCustomerId_FallsBackToTheDealOwner()
    {
        _opportunities.FindCustomerIdAsync(3, Arg.Any<CancellationToken>()).Returns(9);

        var customerId = await _service.ResolveCustomerIdAsync(null, 2, 3);

        Assert.Equal(9, customerId);
        await _leads.DidNotReceive().FindCustomerIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveCustomerId_FallsBackToTheLeadOwner()
    {
        _leads.FindCustomerIdAsync(2, Arg.Any<CancellationToken>()).Returns(7);

        var customerId = await _service.ResolveCustomerIdAsync(null, 2, null);

        Assert.Equal(7, customerId);
    }

    [Fact]
    public async Task ResolveCustomerId_WithoutLinks_ReturnsNull()
    {
        Assert.Null(await _service.ResolveCustomerIdAsync(null, null, null));
    }
}

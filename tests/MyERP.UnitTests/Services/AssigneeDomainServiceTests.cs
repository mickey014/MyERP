using NSubstitute;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;

namespace MyERP.UnitTests.Services;

public class AssigneeDomainServiceTests
{
    private readonly IAssigneeRepository _assignees = Substitute.For<IAssigneeRepository>();
    private readonly AssigneeDomainService _service;

    public AssigneeDomainServiceTests()
    {
        _service = new AssigneeDomainService(_assignees);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EnsureValidAsync_BlankRequest_ClearsOwnerWithoutLookup(string? requested)
    {
        await _service.EnsureValidAsync(requested, "rep-1");

        await _assignees.DidNotReceive().IsActiveCrmUserAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureValidAsync_UnchangedInactiveOwner_IsAllowedWithoutLookup()
    {
        await _service.EnsureValidAsync("retired-1", "retired-1");

        await _assignees.DidNotReceive().IsActiveCrmUserAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureValidAsync_UnchangedOwnerWithWhitespace_IsAllowed()
    {
        await _service.EnsureValidAsync("  rep-1  ", "rep-1");

        await _assignees.DidNotReceive().IsActiveCrmUserAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureValidAsync_NewActiveOwner_IsAllowed()
    {
        _assignees.IsActiveCrmUserAsync("rep-1", Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureValidAsync("rep-1", "rep-2");

        await _assignees.Received(1).IsActiveCrmUserAsync("rep-1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureValidAsync_NewOwnerIsTrimmedBeforeLookup()
    {
        _assignees.IsActiveCrmUserAsync("rep-1", Arg.Any<CancellationToken>()).Returns(true);

        await _service.EnsureValidAsync("  rep-1  ", null);

        await _assignees.Received(1).IsActiveCrmUserAsync("rep-1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EnsureValidAsync_InactiveOrUnknownOwner_ThrowsValidation()
    {
        _assignees.IsActiveCrmUserAsync("retired-1", Arg.Any<CancellationToken>()).Returns(false);

        var exception = await Assert.ThrowsAsync<DomainException>(
            () => _service.EnsureValidAsync("retired-1", null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
        Assert.Equal("Choose someone from the list.", exception.Message);
    }

    [Fact]
    public async Task EnsureValidAsync_BlankCurrentToSameBlank_DoesNotLookup()
    {
        await _service.EnsureValidAsync(null, "   ");

        await _assignees.DidNotReceive().IsActiveCrmUserAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}

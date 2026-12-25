using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Opportunities;
using MyERP.Application.Dtos.Opportunities;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class OpportunityCommandHandlersTests
{
    private readonly IOpportunityRepository _opportunities = Substitute.For<IOpportunityRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly IAssigneeRepository _assignees = Substitute.For<IAssigneeRepository>();
    private readonly OpportunityCommandHandlers _handlers;

    public OpportunityCommandHandlersTests()
    {
        var opportunityRules = new OpportunityDomainService(_opportunities, _customers);
        _handlers = new OpportunityCommandHandlers(
            _opportunities, opportunityRules, new AssigneeDomainService(_assignees));

        // Every test starts from a board where the customer and stage exist.
        _customers.ExistsAsync(1).Returns(true);
        _opportunities.StageExistsAsync(1).Returns(true);
    }

    private static OpportunityRequestDto Request(
        int? customerId = 1,
        string name = "Maria Santos — office supplies renewal",
        int? stageId = 1,
        decimal? estimatedValue = 48000m,
        DateTime? expectedCloseDate = null,
        string? description = null,
        string? assignedTo = null) =>
        new()
        {
            CustomerId = customerId,
            Name = name,
            OpportunityStageId = stageId,
            EstimatedValue = estimatedValue,
            ExpectedCloseDate = expectedCloseDate,
            Description = description,
            AssignedTo = assignedTo
        };

    // ------------------------------------------------------------------
    // Create
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Success_AddsOpportunityAndCommitsOnce()
    {
        var closeDate = new DateTime(2027, 1, 15);

        var result = await _handlers.Handle(
            new CreateOpportunityCommand(
                Request(expectedCloseDate: closeDate, description: "Annual contract"),
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _opportunities.Received(1).AddAsync(Arg.Is<Opportunity>(opportunity =>
            opportunity.CustomerID == 1 &&
            opportunity.Name == "Maria Santos — office supplies renewal" &&
            opportunity.OpportunityStageID == 1 &&
            opportunity.EstimatedValue == 48000m &&
            opportunity.ExpectedCloseDate == closeDate &&
            opportunity.Description == "Annual contract"));
        await _opportunities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_WithAssignedTo_StampsOpportunityOwner()
    {
        _assignees.IsActiveCrmUserAsync("owner-1").Returns(true);

        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(assignedTo: "owner-1"), Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _opportunities.Received(1).AddAsync(
            Arg.Is<Opportunity>(opportunity => opportunity.AssignedTo == "owner-1"));
    }

    [Fact]
    public async Task Create_WithoutCustomer_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(customerId: null), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
        await _opportunities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_UnknownCustomer_ReturnsValidationAndDoesNotSave()
    {
        _customers.ExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(customerId: 99), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
        await _opportunities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_WithoutStage_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(stageId: null), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
    }

    [Fact]
    public async Task Create_UnknownStage_ReturnsValidationAndDoesNotSave()
    {
        _opportunities.StageExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(stageId: 99), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
    }

    [Fact]
    public async Task Create_WithoutValue_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(estimatedValue: null), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
    }

    [Fact]
    public async Task Create_NegativeValue_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateOpportunityCommand(Request(estimatedValue: -1m), Guid.NewGuid()), default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().AddAsync(Arg.Any<Opportunity>());
    }

    // ------------------------------------------------------------------
    // Update
    // ------------------------------------------------------------------

    [Fact]
    public async Task Update_MissingOpportunity_ReturnsNotFound()
    {
        _opportunities.GetByIdAsync(5).Returns((Opportunity?)null);

        var result = await _handlers.Handle(new UpdateOpportunityCommand(5, Request()), default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _opportunities.DidNotReceive().UpdateAsync(Arg.Any<Opportunity>());
        await _opportunities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Update_Success_ChangesOpportunityAndCommitsOnce()
    {
        var opportunity = Opportunity.Create(1, "Old Name", 1, 100m).With("OpportunityID", 5);
        _opportunities.GetByIdAsync(5).Returns(opportunity);

        var result = await _handlers.Handle(
            new UpdateOpportunityCommand(
                5,
                Request(name: "New Name", stageId: 1, estimatedValue: 500m)),
            default);

        Assert.True(result.Succeeded);
        Assert.Equal("New Name", opportunity.Name);
        Assert.Equal(500m, opportunity.EstimatedValue);
        await _opportunities.Received(1).UpdateAsync(opportunity);
        await _opportunities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_InvalidName_ReturnsValidationAndDoesNotSave()
    {
        var opportunity = Opportunity.Create(1, "Old Name", 1, 100m).With("OpportunityID", 5);
        _opportunities.GetByIdAsync(5).Returns(opportunity);

        var result = await _handlers.Handle(
            new UpdateOpportunityCommand(5, Request(name: "   ")),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _opportunities.DidNotReceive().UpdateAsync(Arg.Any<Opportunity>());
        await _opportunities.DidNotReceive().CommitAsync();
    }

    // ------------------------------------------------------------------
    // Move stage
    // ------------------------------------------------------------------

    [Fact]
    public async Task MoveStage_MissingOpportunity_ReturnsNotFound()
    {
        _opportunities.GetByIdAsync(9).Returns((Opportunity?)null);

        var result = await _handlers.Handle(
            new MoveOpportunityStageCommand(9, 2),
            default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _opportunities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task MoveStage_Success_ChangesStageAndCommitsOnce()
    {
        var opportunity = Opportunity.Create(1, "Acme", 1, 1000m).With("OpportunityID", 9);
        _opportunities.GetByIdAsync(9).Returns(opportunity);
        _opportunities.StageExistsAsync(2).Returns(true);

        var result = await _handlers.Handle(
            new MoveOpportunityStageCommand(9, 2),
            default);

        Assert.True(result.Succeeded);
        Assert.Equal(2, opportunity.OpportunityStageID);
        await _opportunities.Received(1).UpdateAsync(opportunity);
        await _opportunities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task MoveStage_UnknownStage_ReturnsValidationAndDoesNotSave()
    {
        var opportunity = Opportunity.Create(1, "Acme", 1, 1000m).With("OpportunityID", 9);
        _opportunities.GetByIdAsync(9).Returns(opportunity);
        _opportunities.StageExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new MoveOpportunityStageCommand(9, 99),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal(1, opportunity.OpportunityStageID);
        await _opportunities.DidNotReceive().UpdateAsync(Arg.Any<Opportunity>());
        await _opportunities.DidNotReceive().CommitAsync();
    }
}

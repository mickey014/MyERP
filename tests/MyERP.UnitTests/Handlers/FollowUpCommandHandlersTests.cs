using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.FollowUps;
using MyERP.Application.Dtos.FollowUps;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class FollowUpCommandHandlersTests
{
    private static readonly DateTime Due = new(2027, 1, 15);

    private readonly IFollowUpRepository _followUps = Substitute.For<IFollowUpRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();
    private readonly IOpportunityRepository _opportunities = Substitute.For<IOpportunityRepository>();
    private readonly IAssigneeRepository _assignees = Substitute.For<IAssigneeRepository>();
    private readonly FollowUpCommandHandlers _handlers;

    public FollowUpCommandHandlersTests()
    {
        var links = new CrmLinkDomainService(_customers, _leads, _opportunities);
        _handlers = new FollowUpCommandHandlers(
            _followUps, links, new AssigneeDomainService(_assignees));

        _customers.ExistsAsync(1).Returns(true);
    }

    private static FollowUpRequestDto Request(
        DateTime? dueDate = null,
        string? notes = "Call back about the quote",
        int? customerId = 1,
        int? leadId = null,
        int? opportunityId = null,
        string? assignedTo = null) =>
        new()
        {
            DueDate = dueDate ?? Due,
            Notes = notes,
            CustomerId = customerId,
            LeadId = leadId,
            OpportunityId = opportunityId,
            AssignedTo = assignedTo
        };

    // ------------------------------------------------------------------
    // Create
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Success_AddsFollowUpAndCommitsOnce()
    {
        var result = await _handlers.Handle(
            new CreateFollowUpCommand(Request(), Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _followUps.Received(1).AddAsync(Arg.Is<FollowUp>(followUp =>
            followUp.DueDate == Due &&
            followUp.Notes == "Call back about the quote" &&
            followUp.CustomerID == 1 &&
            !followUp.IsCompleted));
        await _followUps.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_WithAssignedTo_StampsFollowUpAssignee()
    {
        _assignees.IsActiveCrmUserAsync("rep-2").Returns(true);

        var result = await _handlers.Handle(
            new CreateFollowUpCommand(Request(assignedTo: "rep-2"), Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _followUps.Received(1).AddAsync(
            Arg.Is<FollowUp>(followUp => followUp.AssignedTo == "rep-2"));
    }

    [Fact]
    public async Task Create_LinkedToAnOpportunity_ResolvesTheDealOwner()
    {
        _opportunities.OpportunityExistsAsync(3).Returns(true);
        _opportunities.FindCustomerIdAsync(3).Returns(9);

        var result = await _handlers.Handle(
            new CreateFollowUpCommand(
                Request(customerId: null, opportunityId: 3),
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _followUps.Received(1).AddAsync(Arg.Is<FollowUp>(followUp =>
            followUp.OpportunityID == 3 && followUp.CustomerID == 9));
    }

    [Fact]
    public async Task Create_WithoutAnyLink_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateFollowUpCommand(Request(customerId: null), Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _followUps.DidNotReceive().AddAsync(Arg.Any<FollowUp>());
        await _followUps.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_WithoutDueDate_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateFollowUpCommand(
                Request(dueDate: DateTime.MinValue),
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _followUps.DidNotReceive().AddAsync(Arg.Any<FollowUp>());
    }

    [Fact]
    public async Task Create_OverlongNotes_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateFollowUpCommand(
                Request(notes: new string('a', FollowUp.NotesMaxLength + 1)),
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _followUps.DidNotReceive().AddAsync(Arg.Any<FollowUp>());
    }

    // ------------------------------------------------------------------
    // Update
    // ------------------------------------------------------------------

    [Fact]
    public async Task Update_MissingFollowUp_ReturnsNotFound()
    {
        _followUps.GetByIdAsync(5).Returns((FollowUp?)null);

        var result = await _handlers.Handle(new UpdateFollowUpCommand(5, Request()), default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _followUps.DidNotReceive().UpdateAsync(Arg.Any<FollowUp>());
        await _followUps.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Update_Success_ChangesTheFollowUpAndCommitsOnce()
    {
        var followUp = FollowUp.Create(Due, "Old notes", customerId: 1)
            .With("FollowUpID", 5);
        _followUps.GetByIdAsync(5).Returns(followUp);
        var newDue = new DateTime(2027, 2, 1);

        var result = await _handlers.Handle(
            new UpdateFollowUpCommand(5, Request(dueDate: newDue, notes: "  New notes  ")),
            default);

        Assert.True(result.Succeeded);
        Assert.Equal(newDue, followUp.DueDate);
        Assert.Equal("New notes", followUp.Notes);
        await _followUps.Received(1).UpdateAsync(followUp);
        await _followUps.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_InvalidNotes_ReturnsValidationAndDoesNotSave()
    {
        var followUp = FollowUp.Create(Due, "Old notes", customerId: 1)
            .With("FollowUpID", 5);
        _followUps.GetByIdAsync(5).Returns(followUp);

        var result = await _handlers.Handle(
            new UpdateFollowUpCommand(
                5,
                Request(notes: new string('a', FollowUp.NotesMaxLength + 1))),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Old notes", followUp.Notes);
        await _followUps.DidNotReceive().UpdateAsync(Arg.Any<FollowUp>());
    }

    // ------------------------------------------------------------------
    // Set completed
    // ------------------------------------------------------------------

    [Fact]
    public async Task SetCompleted_True_MarksTheFollowUpDone()
    {
        var followUp = FollowUp.Create(Due, "Call back", customerId: 1)
            .With("FollowUpID", 9);
        _followUps.GetByIdAsync(9).Returns(followUp);

        var result = await _handlers.Handle(
            new SetFollowUpCompletedCommand(9, true),
            default);

        Assert.True(result.Succeeded);
        Assert.True(followUp.IsCompleted);
        Assert.NotNull(followUp.CompletedAt);
        await _followUps.Received(1).CommitAsync();
    }

    [Fact]
    public async Task SetCompleted_False_ReopensTheFollowUp()
    {
        var followUp = FollowUp.Create(Due, "Call back", customerId: 1)
            .With("FollowUpID", 9);
        followUp.Complete(DateTime.UtcNow);
        _followUps.GetByIdAsync(9).Returns(followUp);

        var result = await _handlers.Handle(
            new SetFollowUpCompletedCommand(9, false),
            default);

        Assert.True(result.Succeeded);
        Assert.False(followUp.IsCompleted);
        Assert.Null(followUp.CompletedAt);
        await _followUps.Received(1).CommitAsync();
    }

    [Fact]
    public async Task SetCompleted_MissingFollowUp_ReturnsNotFound()
    {
        _followUps.GetByIdAsync(9).Returns((FollowUp?)null);

        var result = await _handlers.Handle(
            new SetFollowUpCompletedCommand(9, true),
            default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _followUps.DidNotReceive().CommitAsync();
    }
}

using NSubstitute;
using MyERP.Application.CommandHandlers;
using MyERP.Application.Commands.Activities;
using MyERP.Application.Dtos.Activities;
using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.UnitTests.Common;

namespace MyERP.UnitTests.Handlers;

public class ActivityCommandHandlersTests
{
    private static readonly DateTime When = new(2027, 1, 15, 10, 30, 0, DateTimeKind.Utc);

    private readonly IActivityRepository _activities = Substitute.For<IActivityRepository>();
    private readonly ICustomerRepository _customers = Substitute.For<ICustomerRepository>();
    private readonly ILeadRepository _leads = Substitute.For<ILeadRepository>();
    private readonly IOpportunityRepository _opportunities = Substitute.For<IOpportunityRepository>();
    private readonly IAssigneeRepository _assignees = Substitute.For<IAssigneeRepository>();
    private readonly ActivityCommandHandlers _handlers;

    public ActivityCommandHandlersTests()
    {
        var activityRules = new ActivityDomainService(_activities);
        var links = new CrmLinkDomainService(_customers, _leads, _opportunities);
        _handlers = new ActivityCommandHandlers(
            _activities, activityRules, links, new AssigneeDomainService(_assignees));

        // Every test starts from a database where the type and the customer exist.
        _activities.ActivityTypeExistsAsync(1).Returns(true);
        _customers.ExistsAsync(1).Returns(true);
    }

    private static ActivityRequestDto Request(
        int? activityTypeId = 1,
        string subject = "Called about renewal",
        string? description = null,
        DateTime? activityDate = null,
        bool isCompleted = false,
        int? customerId = 1,
        int? leadId = null,
        int? opportunityId = null,
        string? assignedTo = null) =>
        new()
        {
            ActivityTypeId = activityTypeId,
            Subject = subject,
            Description = description,
            ActivityDate = activityDate ?? When,
            IsCompleted = isCompleted,
            CustomerId = customerId,
            LeadId = leadId,
            OpportunityId = opportunityId,
            AssignedTo = assignedTo
        };

    // ------------------------------------------------------------------
    // Create
    // ------------------------------------------------------------------

    [Fact]
    public async Task Create_Success_AddsActivityAndCommitsOnce()
    {
        var result = await _handlers.Handle(
            new CreateActivityCommand(
                Request(description: "Discussed pricing"),
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _activities.Received(1).AddAsync(Arg.Is<Activity>(activity =>
            activity.ActivityTypeID == 1 &&
            activity.Subject == "Called about renewal" &&
            activity.Description == "Discussed pricing" &&
            activity.ActivityDate == When &&
            activity.CustomerID == 1 &&
            !activity.IsCompleted));
        await _activities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_WithAssignedTo_StampsActivityAssignee()
    {
        _assignees.IsActiveCrmUserAsync("actor-1").Returns(true);

        var result = await _handlers.Handle(
            new CreateActivityCommand(Request(assignedTo: "actor-1"), Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _activities.Received(1).AddAsync(
            Arg.Is<Activity>(activity => activity.AssignedTo == "actor-1"));
    }

    [Fact]
    public async Task Create_LinkedToALead_ResolvesThatLeadsCustomer()
    {
        _leads.LeadExistsAsync(2).Returns(true);
        _leads.FindCustomerIdAsync(2).Returns(7);

        var result = await _handlers.Handle(
            new CreateActivityCommand(
                Request(customerId: null, leadId: 2),
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _activities.Received(1).AddAsync(Arg.Is<Activity>(activity =>
            activity.LeadID == 2 && activity.CustomerID == 7));
        await _activities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Create_LinkedToAnOpportunity_ResolvesTheDealOwner()
    {
        _opportunities.OpportunityExistsAsync(3).Returns(true);
        _opportunities.FindCustomerIdAsync(3).Returns(8);

        var result = await _handlers.Handle(
            new CreateActivityCommand(
                Request(customerId: null, opportunityId: 3),
                Guid.NewGuid()),
            default);

        Assert.True(result.Succeeded);
        await _activities.Received(1).AddAsync(Arg.Is<Activity>(activity =>
            activity.OpportunityID == 3 && activity.CustomerID == 8));
    }

    [Fact]
    public async Task Create_WithoutAnyLink_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateActivityCommand(
                Request(customerId: null),
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _activities.DidNotReceive().AddAsync(Arg.Any<Activity>());
        await _activities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Create_UnknownType_ReturnsValidationAndDoesNotSave()
    {
        _activities.ActivityTypeExistsAsync(99).Returns(false);

        var result = await _handlers.Handle(
            new CreateActivityCommand(Request(activityTypeId: 99), Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _activities.DidNotReceive().AddAsync(Arg.Any<Activity>());
    }

    [Fact]
    public async Task Create_WithoutType_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateActivityCommand(Request(activityTypeId: null), Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _activities.DidNotReceive().AddAsync(Arg.Any<Activity>());
    }

    [Fact]
    public async Task Create_WithoutDate_ReturnsValidationAndDoesNotSave()
    {
        var result = await _handlers.Handle(
            new CreateActivityCommand(
                Request(activityDate: DateTime.MinValue),
                Guid.NewGuid()),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _activities.DidNotReceive().AddAsync(Arg.Any<Activity>());
    }

    // ------------------------------------------------------------------
    // Update
    // ------------------------------------------------------------------

    [Fact]
    public async Task Update_MissingActivity_ReturnsNotFound()
    {
        _activities.GetByIdAsync(5L).Returns((Activity?)null);

        var result = await _handlers.Handle(new UpdateActivityCommand(5, Request()), default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _activities.DidNotReceive().UpdateAsync(Arg.Any<Activity>());
        await _activities.DidNotReceive().CommitAsync();
    }

    [Fact]
    public async Task Update_Success_ChangesTheActivityAndCommitsOnce()
    {
        var activity = Activity.Create(1, "Old subject", null, When, customerId: 1)
            .With("ActivityID", 5L);
        _activities.GetByIdAsync(5L).Returns(activity);
        var newDate = new DateTime(2027, 2, 1, 9, 0, 0, DateTimeKind.Utc);

        var result = await _handlers.Handle(
            new UpdateActivityCommand(
                5,
                Request(subject: "  New subject  ", activityDate: newDate, isCompleted: true)),
            default);

        Assert.True(result.Succeeded);
        Assert.Equal("New subject", activity.Subject);
        Assert.Equal(newDate, activity.ActivityDate);
        Assert.True(activity.IsCompleted);
        await _activities.Received(1).UpdateAsync(activity);
        await _activities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task Update_InvalidSubject_ReturnsValidationAndDoesNotSave()
    {
        var activity = Activity.Create(1, "Old subject", null, When)
            .With("ActivityID", 5L);
        _activities.GetByIdAsync(5L).Returns(activity);

        var result = await _handlers.Handle(
            new UpdateActivityCommand(5, Request(subject: "   ")),
            default);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Old subject", activity.Subject);
        await _activities.DidNotReceive().UpdateAsync(Arg.Any<Activity>());
    }

    // ------------------------------------------------------------------
    // Set completed
    // ------------------------------------------------------------------

    [Fact]
    public async Task SetCompleted_True_MarksTheActivityDone()
    {
        var activity = Activity.Create(1, "Call", null, When).With("ActivityID", 9L);
        _activities.GetByIdAsync(9L).Returns(activity);

        var result = await _handlers.Handle(
            new SetActivityCompletedCommand(9, true),
            default);

        Assert.True(result.Succeeded);
        Assert.True(activity.IsCompleted);
        await _activities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task SetCompleted_False_ReopensTheActivity()
    {
        var activity = Activity.Create(1, "Call", null, When, isCompleted: true)
            .With("ActivityID", 9L);
        _activities.GetByIdAsync(9L).Returns(activity);

        var result = await _handlers.Handle(
            new SetActivityCompletedCommand(9, false),
            default);

        Assert.True(result.Succeeded);
        Assert.False(activity.IsCompleted);
        await _activities.Received(1).CommitAsync();
    }

    [Fact]
    public async Task SetCompleted_MissingActivity_ReturnsNotFound()
    {
        _activities.GetByIdAsync(9L).Returns((Activity?)null);

        var result = await _handlers.Handle(
            new SetActivityCompletedCommand(9, true),
            default);

        Assert.Equal(ErrorKind.NotFound, result.Kind);
        await _activities.DidNotReceive().CommitAsync();
    }
}

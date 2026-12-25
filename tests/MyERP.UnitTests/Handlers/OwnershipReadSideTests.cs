using NSubstitute;
using MyERP.Application.QueryHandlers;
using MyERP.Application.Queries.Activities;
using MyERP.Application.Queries.Crm;
using MyERP.Application.Queries.FollowUps;
using MyERP.Application.Queries.Leads;
using MyERP.Application.Queries.Opportunities;
using MyERP.Application.ReadModels.Activities;
using MyERP.Application.ReadModels.Crm;
using MyERP.Application.ReadModels.FollowUps;
using MyERP.Application.ReadModels.Leads;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.UnitTests.Handlers;

public class OwnershipReadSideTests
{
    private static IReadOnlyDictionary<string, string> Names(params (string Id, string Name)[] people) =>
        people.ToDictionary(person => person.Id, person => person.Name);

    // ------------------------------------------------------------------
    // Assignee options
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetAssigneeOptions_DelegatesSelectedIdToRepository()
    {
        var queries = Substitute.For<IAssigneeQueryRepository>();
        var options = new AssigneeOptionsReadModel
        {
            Users =
            [
                new AssigneeOptionReadModel { Id = "u1", Name = "Ana" }
            ]
        };
        queries.GetOptionsAsync("u1", Arg.Any<CancellationToken>()).Returns(options);
        var handlers = new AssigneeQueryHandlers(queries);

        var result = await handlers.Handle(new GetAssigneeOptionsQuery("u1"), default);

        Assert.Same(options, result);
        await queries.Received(1).GetOptionsAsync("u1", Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------
    // Lead list
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetLeads_WhenMine_PassesCurrentUserAndEnrichesOwnerNames()
    {
        var queries = Substitute.For<ILeadQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        var list = new LeadListReadModel
        {
            TotalCount = 4,
            Items =
            [
                new LeadSummaryReadModel { LeadID = 1, AssignedTo = "u1" },
                new LeadSummaryReadModel { LeadID = 2, AssignedTo = "gone-1" },
                new LeadSummaryReadModel { LeadID = 3, AssignedTo = null }
            ]
        };
        queries.GetListAsync(null, null, "u1", Arg.Any<CancellationToken>()).Returns(list);
        assignees.GetNamesAsync(Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>())
            .Returns(Names(("u1", "Ana Cruz"), ("gone-1", "Old Owner")));
        var handlers = new LeadQueryHandlers(queries, assignees);

        var result = await handlers.Handle(
            new GetLeadsQuery(Mine: true, CurrentUserId: "u1"),
            default);

        Assert.True(result.Mine);
        Assert.Equal(4, result.TotalCount);
        Assert.Equal("Ana Cruz", result.Items[0].OwnerName);
        Assert.Equal("Old Owner", result.Items[1].OwnerName);
        Assert.Null(result.Items[2].OwnerName);
        await queries.Received(1).GetListAsync(null, null, "u1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetLeads_WhenNotMine_DoesNotFilterByAssignee()
    {
        var queries = Substitute.For<ILeadQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        queries.GetListAsync(null, null, null, Arg.Any<CancellationToken>())
            .Returns(new LeadListReadModel());
        assignees.GetNamesAsync(Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>())
            .Returns(Names());
        var handlers = new LeadQueryHandlers(queries, assignees);

        var result = await handlers.Handle(
            new GetLeadsQuery(Mine: false, CurrentUserId: "u1"),
            default);

        Assert.False(result.Mine);
        await queries.Received(1).GetListAsync(null, null, null, Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------
    // Opportunity board
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetOpportunityBoard_WhenMine_EnrichesCardOwnerNames()
    {
        var queries = Substitute.For<IOpportunityQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        var board = new OpportunityBoardReadModel
        {
            Columns =
            [
                new OpportunityColumnReadModel
                {
                    Name = "Qualified",
                    Cards =
                    [
                        new OpportunityCardReadModel { OpportunityID = 1, AssignedTo = "u1" },
                        new OpportunityCardReadModel { OpportunityID = 2, AssignedTo = null }
                    ]
                }
            ]
        };
        queries.GetBoardAsync(null, "u1", Arg.Any<CancellationToken>()).Returns(board);
        assignees.GetNamesAsync(Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>())
            .Returns(Names(("u1", "Ana Cruz")));
        var handlers = new OpportunityQueryHandlers(queries, assignees);

        var result = await handlers.Handle(
            new GetOpportunityBoardQuery(Mine: true, CurrentUserId: "u1"),
            default);

        Assert.True(result.Mine);
        Assert.Equal("Ana Cruz", result.Columns[0].Cards[0].OwnerName);
        Assert.Null(result.Columns[0].Cards[1].OwnerName);
        await queries.Received(1).GetBoardAsync(null, "u1", Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------
    // Activity list
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetActivityList_WhenMine_EnrichesOwnerNames()
    {
        var queries = Substitute.For<IActivityQueryRepository>();
        var links = Substitute.For<ICrmLinkQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        var list = new ActivityListReadModel
        {
            Items =
            [
                new ActivityRowReadModel { ActivityID = 1, AssignedTo = "u1" },
                new ActivityRowReadModel { ActivityID = 2, AssignedTo = "unknown" }
            ]
        };
        queries.GetListAsync(null, null, null, "u1", Arg.Any<CancellationToken>())
            .Returns(list);
        assignees.GetNamesAsync(Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>())
            .Returns(Names(("u1", "Ana Cruz")));
        var handlers = new ActivityQueryHandlers(queries, links, assignees);

        var result = await handlers.Handle(
            new GetActivityListQuery(Mine: true, CurrentUserId: "u1"),
            default);

        Assert.True(result.Mine);
        Assert.Equal("Ana Cruz", result.Items[0].OwnerName);
        Assert.Null(result.Items[1].OwnerName);
        await queries.Received(1).GetListAsync(null, null, null, "u1", Arg.Any<CancellationToken>());
    }

    // ------------------------------------------------------------------
    // Follow-up list and due bell
    // ------------------------------------------------------------------

    [Fact]
    public async Task GetFollowUpList_WhenMine_EnrichesOwnerNames()
    {
        var queries = Substitute.For<IFollowUpQueryRepository>();
        var links = Substitute.For<ICrmLinkQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        var list = new FollowUpListReadModel
        {
            Status = "pending",
            Items =
            [
                new FollowUpRowReadModel { FollowUpID = 1, AssignedTo = "u1" },
                new FollowUpRowReadModel { FollowUpID = 2, AssignedTo = null }
            ]
        };
        queries.GetListAsync("pending", null, "u1", Arg.Any<CancellationToken>())
            .Returns(list);
        assignees.GetNamesAsync(Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>())
            .Returns(Names(("u1", "Ana Cruz")));
        var handlers = new FollowUpQueryHandlers(queries, links, assignees);

        var result = await handlers.Handle(
            new GetFollowUpListQuery(Mine: true, CurrentUserId: "u1"),
            default);

        Assert.True(result.Mine);
        Assert.Equal("Ana Cruz", result.Items[0].OwnerName);
        Assert.Null(result.Items[1].OwnerName);
        await queries.Received(1).GetListAsync("pending", null, "u1", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetDueFollowUpsForUser_DelegatesUserIdAndMaxItems()
    {
        var queries = Substitute.For<IFollowUpQueryRepository>();
        var links = Substitute.For<ICrmLinkQueryRepository>();
        var assignees = Substitute.For<IAssigneeQueryRepository>();
        var due = new DueFollowUpsReadModel
        {
            Count = 7,
            OverdueCount = 2,
            Items =
            [
                new DueFollowUpReadModel { FollowUpID = 1, Notes = "Call back" }
            ]
        };
        queries.GetDueForUserAsync("u1", 5, Arg.Any<CancellationToken>()).Returns(due);
        var handlers = new FollowUpQueryHandlers(queries, links, assignees);

        var result = await handlers.Handle(new GetDueFollowUpsForUserQuery("u1", 5), default);

        Assert.Same(due, result);
        await queries.Received(1).GetDueForUserAsync("u1", 5, Arg.Any<CancellationToken>());
        await assignees.DidNotReceive().GetNamesAsync(
            Arg.Any<IEnumerable<string?>>(), Arg.Any<CancellationToken>());
    }
}

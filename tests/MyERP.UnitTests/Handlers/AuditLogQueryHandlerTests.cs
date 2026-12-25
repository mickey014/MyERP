using NSubstitute;
using MyERP.Application.QueryHandlers;
using MyERP.Application.Queries.Auditing;
using MyERP.Application.ReadModels.Auditing;

namespace MyERP.UnitTests.Handlers;

public class AuditLogQueryHandlerTests
{
    [Fact]
    public async Task Handle_ForwardsFilters_AndLoadsEntityNames()
    {
        var queries = Substitute.For<IAuditLogQueryRepository>();
        var page = new AuditLogPageReadModel
        {
            Page = 2,
            TotalCount = 60,
            Items = [new AuditLogEntryReadModel { AuditLogID = 7, Action = "Created Category" }]
        };
        IReadOnlyList<string> names = ["Category", "User"];
        queries.GetPageAsync(
                Arg.Is<AuditLogFilter>(filter =>
                    filter.Search == "Frozen"
                    && filter.EntityName == "Category"
                    && filter.FromDate == new DateTime(2026, 12, 1)
                    && filter.ToDate == new DateTime(2026, 12, 16)
                    && filter.Page == 2),
                Arg.Any<CancellationToken>())
            .Returns(page);
        queries.GetEntityNamesAsync(Arg.Any<CancellationToken>()).Returns(names);
        var handler = new AuditLogQueryHandlers(queries);

        var result = await handler.Handle(
            new GetAuditLogPageQuery(
                "Frozen",
                "Category",
                new DateTime(2026, 12, 1),
                new DateTime(2026, 12, 16),
                2),
            CancellationToken.None);

        Assert.Same(page, result);
        Assert.Equal(names, result.EntityNames);
        Assert.Equal("Created Category", result.Items[0].Action);
        await queries.Received(1).GetEntityNamesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DefaultsPageSize_AndComputesTotalPages()
    {
        var queries = Substitute.For<IAuditLogQueryRepository>();
        queries.GetPageAsync(Arg.Any<AuditLogFilter>(), Arg.Any<CancellationToken>())
            .Returns(new AuditLogPageReadModel { TotalCount = 51 });
        var handler = new AuditLogQueryHandlers(queries);

        var result = await handler.Handle(
            new GetAuditLogPageQuery(null, null, null, null),
            CancellationToken.None);

        Assert.Equal(50, result.PageSize);
        Assert.Equal(2, result.TotalPages);
    }
}

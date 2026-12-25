using NSubstitute;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;
using MyERP.Application.Services.Security;
using MyERP.Domain.Security;

namespace MyERP.UnitTests.Security;

public class AccessExpiryServiceTests
{
    private readonly IUserAdminRepository _users = Substitute.For<IUserAdminRepository>();
    private readonly IAuditTrail _audit = Substitute.For<IAuditTrail>();
    private readonly ISessionNotifier _sessions = Substitute.For<ISessionNotifier>();
    private readonly AccessExpiryService _service;

    public AccessExpiryServiceTests()
    {
        _service = new AccessExpiryService(_users, _audit, _sessions);
    }

    private static AdminUser User(string id, bool isSuperAdmin = false) => new()
    {
        Id = id,
        FullName = "Expired User",
        Email = $"{id}@example.com",
        Role = AppRoles.Cashier,
        IsActive = true,
        IsSuperAdmin = isSuperAdmin,
        AccessExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1)
    };

    [Fact]
    public async Task DeactivateExpired_Deactivates_Audits_And_Notifies()
    {
        _users.ListExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([User("u1")]);
        _users.SetActiveAsync("u1", false, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var count = await _service.DeactivateExpiredAsync(CancellationToken.None);

        Assert.Equal(1, count);
        await _users.Received(1).SetActiveAsync("u1", false, Arg.Any<CancellationToken>());
        await _audit.Received(1).LogAsync(
            "Deactivated user (access expired)",
            "User",
            "u1",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object>(value => value != null && value.ToString()!.Contains("u1@example.com")),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            Arg.Any<CancellationToken>());
        await _sessions.Received(1).NotifySessionEndedAsync(
            "u1", "expired", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeactivateExpired_Skips_SuperAdmin()
    {
        _users.ListExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([User("super", isSuperAdmin: true)]);

        var count = await _service.DeactivateExpiredAsync(CancellationToken.None);

        Assert.Equal(0, count);
        await _users.DidNotReceive().SetActiveAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        await _sessions.DidNotReceive().NotifySessionEndedAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeactivateExpired_Does_Not_Notify_When_Deactivation_Fails()
    {
        _users.ListExpiredActiveAsync(Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([User("u1")]);
        _users.SetActiveAsync("u1", false, Arg.Any<CancellationToken>())
            .Returns(Result.Failure("Could not deactivate."));

        var count = await _service.DeactivateExpiredAsync(CancellationToken.None);

        Assert.Equal(0, count);
        await _audit.DidNotReceive().LogAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(),
            Arg.Any<object?>(), Arg.Any<object?>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
        await _sessions.DidNotReceive().NotifySessionEndedAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}

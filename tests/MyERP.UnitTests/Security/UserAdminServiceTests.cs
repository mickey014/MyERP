using NSubstitute;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Common;
using MyERP.Application.ReadModels.Security;
using MyERP.Application.Services.Security;
using MyERP.Domain.Enums;
using MyERP.Domain.Security;

namespace MyERP.UnitTests.Security;

public class UserAdminServiceTests
{
    private readonly IUserAdminRepository _users = Substitute.For<IUserAdminRepository>();
    private readonly IAuditTrail _audit = Substitute.For<IAuditTrail>();
    private readonly ISessionNotifier _sessions = Substitute.For<ISessionNotifier>();
    private readonly UserAdminService _service;

    public UserAdminServiceTests()
    {
        _service = new UserAdminService(_users, _audit, _sessions);
    }

    private static AdminUser User(
        string id,
        string role = AppRoles.Cashier,
        bool isActive = true,
        bool isSuperAdmin = false,
        DateTime? accessExpiresAtUtc = null) => new()
    {
        Id = id,
        FullName = "Test User",
        Email = $"{id}@example.com",
        Role = role,
        IsActive = isActive,
        IsSuperAdmin = isSuperAdmin,
        AccessExpiresAtUtc = accessExpiresAtUtc
    };

    [Fact]
    public async Task Create_InvalidRole_ReturnsValidationWithoutWriting()
    {
        var result = await _service.CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", "Superuser", null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Equal("Choose a valid role.", result.Error);
        await _users.DidNotReceive().CreateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_PastExpiry_ReturnsValidationWithoutWriting()
    {
        var result = await _service.CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", AppRoles.Cashier,
            DateTime.UtcNow.AddMinutes(-1), CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("future", result.Error);
        await _users.DidNotReceive().CreateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ValidRole_DelegatesToRepository()
    {
        _users.CreateAsync(
                "Ana", "ana@example.com", "Passw0rd", AppRoles.Manager, null, Arg.Any<CancellationToken>())
            .Returns(Result<string>.Success("new-user-id"));

        var result = await _service.CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", AppRoles.Manager, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", AppRoles.Manager, null, Arg.Any<CancellationToken>());
        await _audit.Received(1).LogAsync(
            "Created user",
            "User",
            "new-user-id",
            Arg.Is<object?>(value => value == null),
            Arg.Is<object>(value => value != null
                && value.ToString()!.Contains("ana@example.com")
                && !value.ToString()!.Contains("Passw0rd")),
            Arg.Is<string?>(value => value == null),
            Arg.Is<string?>(value => value == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_FutureExpiry_DelegatesToRepository()
    {
        var expires = DateTime.UtcNow.AddHours(2);
        _users.CreateAsync(
                "Ana", "ana@example.com", "Passw0rd", AppRoles.Cashier, expires, Arg.Any<CancellationToken>())
            .Returns(Result<string>.Success("new-user-id"));

        var result = await _service.CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", AppRoles.Cashier, expires, CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).CreateAsync(
            "Ana", "ana@example.com", "Passw0rd", AppRoles.Cashier, expires, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_InvalidRole_ReturnsValidationWithoutReadingOrWriting()
    {
        var result = await _service.UpdateAsync(
            "u1", "Ana", "Superuser", null, null, null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        await _users.DidNotReceive().GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_PastExpiry_ReturnsValidationWithoutWriting()
    {
        var result = await _service.UpdateAsync(
            "u1", "Ana", AppRoles.Cashier, null, DateTime.UtcNow.AddMinutes(-1), null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("future", result.Error);
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_MissingUser_ReturnsNotFound()
    {
        _users.GetAsync("u1", Arg.Any<CancellationToken>()).Returns((AdminUser?)null);

        var result = await _service.UpdateAsync(
            "u1", "Ana", AppRoles.Cashier, null, null, null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task Update_LastActiveAdministrator_RoleChangeIsRejected()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator));
        _users.HasOtherActiveAdministratorAsync("admin", Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await _service.UpdateAsync(
            "admin", "Admin", AppRoles.Manager, null, null, null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("only active administrator", result.Error);
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_OnlyActiveAdministrator_WithExpiry_IsRejected()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator));
        _users.HasOtherActiveAdministratorAsync("admin", Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await _service.UpdateAsync(
            "admin", "Admin", AppRoles.Administrator, null,
            DateTime.UtcNow.AddHours(1), "other-admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("only active administrator", result.Error);
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_Administrator_WithAnotherActiveAdministrator_CanChangeRole()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator));
        _users.HasOtherActiveAdministratorAsync("admin", Arg.Any<CancellationToken>())
            .Returns(true);
        _users.UpdateAsync("admin", "Admin", AppRoles.Manager, null, null, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.UpdateAsync(
            "admin", "Admin", AppRoles.Manager, null, null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).UpdateAsync(
            "admin", "Admin", AppRoles.Manager, null, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_UnchangedRole_DoesNotTouchRoles()
    {
        _users.GetAsync("u1", Arg.Any<CancellationToken>())
            .Returns(User("u1", AppRoles.Cashier));
        _users.UpdateAsync("u1", "Ana", null, "NewPassw0rd", null, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.UpdateAsync(
            "u1", "Ana", AppRoles.Cashier, "NewPassw0rd", null, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.DidNotReceive().HasOtherActiveAdministratorAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _users.Received(1).UpdateAsync(
            "u1", "Ana", null, "NewPassw0rd", null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_Sets_And_Clears_Expiry_And_Audits_It()
    {
        var expires = DateTime.UtcNow.AddHours(1);
        _users.GetAsync("u1", Arg.Any<CancellationToken>())
            .Returns(User("u1", AppRoles.Cashier));
        _users.UpdateAsync("u1", "Test User", null, null, expires, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.UpdateAsync(
            "u1", "Test User", AppRoles.Cashier, null, expires, null, CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).UpdateAsync(
            "u1", "Test User", null, null, expires, Arg.Any<CancellationToken>());
        await _audit.Received(1).LogAsync(
            "Updated user",
            "User",
            "u1",
            Arg.Any<object?>(),
            Arg.Is<object>(value => value != null && value.ToString()!.Contains("AccessExpiresAtUtc")),
            Arg.Any<string?>(),
            Arg.Any<string?>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_SuperAdmin_ByAnotherUser_IsRejected()
    {
        _users.GetAsync("super", Arg.Any<CancellationToken>())
            .Returns(User("super", AppRoles.Administrator, isSuperAdmin: true));

        var result = await _service.UpdateAsync(
            "super", "Renamed", AppRoles.Administrator, null, null, "other-admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("super admin account can only be edited by itself", result.Error);
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_SuperAdmin_WithExpiry_IsRejected()
    {
        _users.GetAsync("super", Arg.Any<CancellationToken>())
            .Returns(User("super", AppRoles.Administrator, isSuperAdmin: true));

        var result = await _service.UpdateAsync(
            "super", "Renamed", AppRoles.Administrator, null,
            DateTime.UtcNow.AddHours(1), "super", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("cannot have an access expiry", result.Error);
        await _users.DidNotReceive().UpdateAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string?>(), Arg.Any<string?>(),
            Arg.Any<DateTime?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_SuperAdmin_ByItself_IsAllowed()
    {
        _users.GetAsync("super", Arg.Any<CancellationToken>())
            .Returns(User("super", AppRoles.Administrator, isSuperAdmin: true));
        _users.UpdateAsync("super", "Renamed", null, null, null, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.UpdateAsync(
            "super", "Renamed", AppRoles.Administrator, null, null, "super", CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).UpdateAsync(
            "super", "Renamed", null, null, null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_SelfDeactivation_IsRejectedBeforeLookup()
    {
        var result = await _service.SetActiveAsync(
            "u1", active: false, actorId: "u1", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("You can't deactivate your own account.", result.Error);
        await _users.DidNotReceive().GetAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _users.DidNotReceive().SetActiveAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_MissingUser_ReturnsNotFound()
    {
        _users.GetAsync("u1", Arg.Any<CancellationToken>()).Returns((AdminUser?)null);

        var result = await _service.SetActiveAsync(
            "u1", active: false, actorId: "admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.NotFound, result.Kind);
    }

    [Fact]
    public async Task SetActive_LastActiveAdministrator_DeactivationIsRejected()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator));
        _users.HasOtherActiveAdministratorAsync("admin", Arg.Any<CancellationToken>())
            .Returns(false);

        var result = await _service.SetActiveAsync(
            "admin", active: false, actorId: "someone-else", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("only active administrator", result.Error);
        await _users.DidNotReceive().SetActiveAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_Administrator_WithAnotherActiveAdministrator_CanDeactivate()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator));
        _users.HasOtherActiveAdministratorAsync("admin", Arg.Any<CancellationToken>())
            .Returns(true);
        _users.SetActiveAsync("admin", false, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.SetActiveAsync(
            "admin", active: false, actorId: "other-admin", CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).SetActiveAsync("admin", false, Arg.Any<CancellationToken>());
        await _sessions.Received(1).NotifySessionEndedAsync(
            "admin", "deactivated", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_ActivateAdministrator_IsAlwaysAllowed()
    {
        _users.GetAsync("admin", Arg.Any<CancellationToken>())
            .Returns(User("admin", AppRoles.Administrator, isActive: false));
        _users.SetActiveAsync("admin", true, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.SetActiveAsync(
            "admin", active: true, actorId: "someone-else", CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.DidNotReceive().HasOtherActiveAdministratorAsync(
            Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _users.Received(1).SetActiveAsync("admin", true, Arg.Any<CancellationToken>());
        await _sessions.DidNotReceive().NotifySessionEndedAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_SuperAdmin_Deactivation_IsRejected()
    {
        _users.GetAsync("super", Arg.Any<CancellationToken>())
            .Returns(User("super", AppRoles.Administrator, isSuperAdmin: true));

        var result = await _service.SetActiveAsync(
            "super", active: false, actorId: "other-admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("super admin account", result.Error);
        await _users.DidNotReceive().SetActiveAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_SuperAdmin_Activation_IsRejected()
    {
        _users.GetAsync("super", Arg.Any<CancellationToken>())
            .Returns(User("super", AppRoles.Administrator, isActive: false, isSuperAdmin: true));

        var result = await _service.SetActiveAsync(
            "super", active: true, actorId: "other-admin", CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorKind.Validation, result.Kind);
        Assert.Contains("super admin account", result.Error);
        await _users.DidNotReceive().SetActiveAsync(
            Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetActive_RegularUser_Delegates()
    {
        _users.GetAsync("u1", Arg.Any<CancellationToken>())
            .Returns(User("u1", AppRoles.Cashier));
        _users.SetActiveAsync("u1", false, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await _service.SetActiveAsync(
            "u1", active: false, actorId: "admin", CancellationToken.None);

        Assert.True(result.Succeeded);
        await _users.Received(1).SetActiveAsync("u1", false, Arg.Any<CancellationToken>());
    }
}

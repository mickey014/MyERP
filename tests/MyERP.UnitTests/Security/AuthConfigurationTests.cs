using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using MyERP.Domain.Security;
using MyERP.Web.Configuration;
using AppRoles = MyERP.Domain.Security.AppRoles;

namespace MyERP.UnitTests.Security;

public class AuthSettingsTests
{
    [Fact]
    public void Defaults_MatchScaffoldPolicy()
    {
        var settings = new AuthSettings();

        Assert.Equal(3, settings.IdleTimeoutMinutesClamped);
        Assert.Equal(14, settings.RememberMeDaysClamped);
        Assert.False(settings.RememberedSessionsSkipIdleTimeout);
    }

    [Theory]
    [InlineData(-10, 1)]
    [InlineData(0, 1)]
    [InlineData(3, 3)]
    [InlineData(999, 240)]
    public void IdleTimeoutMinutes_IsClampedToFiveMinuteRange(int configured, int expected)
    {
        var settings = new AuthSettings { IdleTimeoutMinutes = configured };

        Assert.Equal(expected, settings.IdleTimeoutMinutesClamped);
    }

    [Theory]
    [InlineData(-10, 1)]
    [InlineData(0, 1)]
    [InlineData(14, 14)]
    [InlineData(999, 90)]
    public void RememberMeDays_IsClampedToNinetyDayRange(int configured, int expected)
    {
        var settings = new AuthSettings { RememberMeDays = configured };

        Assert.Equal(expected, settings.RememberMeDaysClamped);
    }
}

public class AppPoliciesTests
{
    private static async Task<bool> AuthorizeAsync(string role, string policy)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(AppPolicies.Register);
        await using var provider = services.BuildServiceProvider();

        var authorization = provider.GetRequiredService<IAuthorizationService>();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.Name, "test@example.com"),
                new Claim(ClaimTypes.Role, role)
            },
            authenticationType: "Test"));

        return (await authorization.AuthorizeAsync(principal, resource: null, policyName: policy)).Succeeded;
    }

    [Theory]
    [InlineData(AppRoles.Administrator, AppPolicies.PosEnter, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.PosManage, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.CrmEnter, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.CrmFull, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.ReportsAccess, true)]
    [InlineData(AppRoles.Administrator, AppPolicies.AdminOnly, true)]
    [InlineData(AppRoles.Manager, AppPolicies.PosEnter, true)]
    [InlineData(AppRoles.Manager, AppPolicies.PosManage, true)]
    [InlineData(AppRoles.Manager, AppPolicies.CrmEnter, true)]
    [InlineData(AppRoles.Manager, AppPolicies.CrmFull, true)]
    [InlineData(AppRoles.Manager, AppPolicies.ReportsAccess, true)]
    [InlineData(AppRoles.Manager, AppPolicies.AdminOnly, false)]
    [InlineData(AppRoles.Cashier, AppPolicies.PosEnter, true)]
    [InlineData(AppRoles.Cashier, AppPolicies.PosManage, false)]
    [InlineData(AppRoles.Cashier, AppPolicies.CrmEnter, true)]
    [InlineData(AppRoles.Cashier, AppPolicies.CrmFull, false)]
    [InlineData(AppRoles.Cashier, AppPolicies.ReportsAccess, false)]
    [InlineData(AppRoles.Cashier, AppPolicies.AdminOnly, false)]
    [InlineData(AppRoles.Sales, AppPolicies.PosEnter, true)]
    [InlineData(AppRoles.Sales, AppPolicies.PosManage, false)]
    [InlineData(AppRoles.Sales, AppPolicies.CrmEnter, true)]
    [InlineData(AppRoles.Sales, AppPolicies.CrmFull, true)]
    [InlineData(AppRoles.Sales, AppPolicies.ReportsAccess, false)]
    [InlineData(AppRoles.Sales, AppPolicies.AdminOnly, false)]
    [InlineData(AppRoles.CrmUser, AppPolicies.PosEnter, false)]
    [InlineData(AppRoles.CrmUser, AppPolicies.PosManage, false)]
    [InlineData(AppRoles.CrmUser, AppPolicies.CrmEnter, true)]
    [InlineData(AppRoles.CrmUser, AppPolicies.CrmFull, true)]
    [InlineData(AppRoles.CrmUser, AppPolicies.ReportsAccess, false)]
    [InlineData(AppRoles.CrmUser, AppPolicies.AdminOnly, false)]
    public async Task AccessMatrix_MatchesPhase10Policy(string role, string policy, bool expected)
    {
        Assert.Equal(expected, await AuthorizeAsync(role, policy));
    }

    [Fact]
    public async Task PolicyNames_MatchWebConstants()
    {
        Assert.Equal(PolicyNames.PosEnter, AppPolicies.PosEnter);
        Assert.Equal(PolicyNames.PosManage, AppPolicies.PosManage);
        Assert.Equal(PolicyNames.CrmEnter, AppPolicies.CrmEnter);
        Assert.Equal(PolicyNames.CrmFull, AppPolicies.CrmFull);
        Assert.Equal(PolicyNames.ReportsAccess, AppPolicies.ReportsAccess);
        Assert.Equal(PolicyNames.AdminOnly, AppPolicies.AdminOnly);
        Assert.True(await AuthorizeAsync(AppRoles.Cashier, PolicyNames.PosEnter));
    }

    [Fact]
    public async Task FallbackPolicy_RequiresAuthenticatedUser()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization(AppPolicies.Register);
        await using var provider = services.BuildServiceProvider();
        var authorization = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        var fallback = await authorization.GetFallbackPolicyAsync();

        Assert.NotNull(fallback);
        Assert.Contains(fallback!.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }
}

public class SessionPolicyTests
{
    private static DefaultHttpContext ContextWithUser(
        bool authenticated,
        IAuthenticationService? authentication = null)
    {
        var identity = authenticated
            ? new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "ana@example.com") }, "Test")
            : new ClaimsIdentity();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(identity)
        };

        if (authentication is not null)
        {
            var services = new ServiceCollection();
            services.AddSingleton(authentication);
            context.RequestServices = services.BuildServiceProvider();
        }

        return context;
    }

    [Fact]
    public async Task AnonymousVisitor_HasNoIdleTimeout()
    {
        var context = ContextWithUser(authenticated: false);

        var seconds = await SessionPolicy.GetIdleTimeoutSecondsAsync(
            context, new AuthSettings { IdleTimeoutMinutes = 5 });

        Assert.Equal(0, seconds);
    }

    [Fact]
    public async Task SignedInUser_GetsClampedMinutesInSeconds()
    {
        var context = ContextWithUser(authenticated: true);

        var seconds = await SessionPolicy.GetIdleTimeoutSecondsAsync(
            context, new AuthSettings { IdleTimeoutMinutes = 999 });

        Assert.Equal(240 * 60, seconds);
    }

    [Fact]
    public async Task PersistentSession_IsExemptWhenConfigured()
    {
        var authentication = Substitute.For<IAuthenticationService>();
        authentication
            .AuthenticateAsync(Arg.Any<HttpContext>(), IdentityConstants.ApplicationScheme)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity()),
                new AuthenticationProperties { IsPersistent = true },
                "Cookies")));

        var context = ContextWithUser(authenticated: true, authentication);

        var seconds = await SessionPolicy.GetIdleTimeoutSecondsAsync(
            context,
            new AuthSettings
            {
                IdleTimeoutMinutes = 5,
                RememberedSessionsSkipIdleTimeout = true
            });

        Assert.Equal(0, seconds);
    }

    [Fact]
    public async Task NonPersistentSession_StillGetsTimeoutWhenExemptionEnabled()
    {
        var authentication = Substitute.For<IAuthenticationService>();
        authentication
            .AuthenticateAsync(Arg.Any<HttpContext>(), IdentityConstants.ApplicationScheme)
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity()),
                new AuthenticationProperties { IsPersistent = false },
                "Cookies")));

        var context = ContextWithUser(authenticated: true, authentication);

        var seconds = await SessionPolicy.GetIdleTimeoutSecondsAsync(
            context,
            new AuthSettings
            {
                IdleTimeoutMinutes = 5,
                RememberedSessionsSkipIdleTimeout = true
            });

        Assert.Equal(5 * 60, seconds);
    }
}

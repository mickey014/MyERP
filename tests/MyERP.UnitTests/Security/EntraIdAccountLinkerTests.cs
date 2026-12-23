using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using MyERP.Infrastructure.Persistence;
using MyERP.Web.Configuration;

namespace MyERP.UnitTests.Security;

public class EntraIdAccountLinkerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ClientId = Guid.NewGuid();

    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;

    public EntraIdAccountLinkerTests()
    {
        userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            null,
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            null,
            null,
            null,
            NullLogger<UserManager<ApplicationUser>>.Instance);

        signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            userManager,
            Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<ApplicationUser>>.Instance,
            Substitute.For<IAuthenticationSchemeProvider>(),
            new DefaultUserConfirmation<ApplicationUser>());
    }

    private EntraIdAccountLinker CreateLinker(bool enabled = true)
    {
        return new EntraIdAccountLinker(
            userManager,
            signInManager,
            Options.Create(new EntraIdSettings
            {
                Enabled = enabled,
                TenantId = TenantId.ToString(),
                ClientId = ClientId.ToString(),
                ClientSecret = "test-secret"
            }));
    }

    private static ApplicationUser User(string id = "u1", string email = "ana@example.com") => new()
    {
        Id = id,
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        FullName = "Ana"
    };

    private static ExternalLoginInfo LoginInfo(
        string providerKey = "entra-oid-1",
        string? email = "ana@example.com",
        string? tenantId = null)
    {
        var claims = new List<Claim>
        {
            new("tid", tenantId ?? TenantId.ToString()),
            new("oid", providerKey),
            new(ClaimTypes.NameIdentifier, providerKey)
        };

        if (email is not null)
        {
            claims.Add(new Claim("preferred_username", email));
        }

        return new ExternalLoginInfo(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "EntraId")),
            EntraIdAuthentication.Scheme,
            providerKey,
            "Microsoft Entra ID");
    }

    private void AllowSignIn(ApplicationUser user)
    {
        userManager.IsLockedOutAsync(user).Returns(false);
        signInManager.CanSignInAsync(user).Returns(true);
        signInManager.ExternalLoginSignInAsync(
                EntraIdAuthentication.Scheme,
                Arg.Any<string>(),
                false,
                false)
            .Returns(SignInResult.Success);
    }

    [Fact]
    public async Task Already_Linked_User_Signs_In_Without_Email_Matching()
    {
        var user = User();
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns(user);
        AllowSignIn(user);

        var result = await CreateLinker().SignInAsync(LoginInfo(email: null));

        Assert.True(result.Succeeded);
        Assert.Same(user, result.User);
        await userManager.DidNotReceive().FindByEmailAsync(Arg.Any<string>());
        await userManager.DidNotReceive().AddLoginAsync(Arg.Any<ApplicationUser>(), Arg.Any<UserLoginInfo>());
    }

    [Fact]
    public async Task Unlinked_User_With_Matching_Local_Email_Is_Linked_Then_Signed_In()
    {
        var user = User();
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns((ApplicationUser?)null);
        userManager.FindByEmailAsync("ana@example.com").Returns(user);
        userManager.AddLoginAsync(user, Arg.Any<UserLoginInfo>()).Returns(IdentityResult.Success);
        AllowSignIn(user);

        var result = await CreateLinker().SignInAsync(LoginInfo());

        Assert.True(result.Succeeded);
        Assert.Same(user, result.User);
        await userManager.Received(1).AddLoginAsync(
            user,
            Arg.Is<UserLoginInfo>(login =>
                login.LoginProvider == EntraIdAuthentication.Scheme && login.ProviderKey == "entra-oid-1"));
        await signInManager.Received(1).ExternalLoginSignInAsync(
            EntraIdAuthentication.Scheme, "entra-oid-1", false, false);
    }

    [Fact]
    public async Task Unknown_Directory_User_Is_Not_Auto_Provisioned()
    {
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns((ApplicationUser?)null);
        userManager.FindByEmailAsync("unknown@example.com").Returns((ApplicationUser?)null);

        var result = await CreateLinker().SignInAsync(LoginInfo(email: "unknown@example.com"));

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.NoMatchingAccount, result.Outcome);
        await userManager.DidNotReceive().AddLoginAsync(Arg.Any<ApplicationUser>(), Arg.Any<UserLoginInfo>());
        await signInManager.DidNotReceive().ExternalLoginSignInAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Missing_Email_On_Unlinked_User_Is_Rejected()
    {
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns((ApplicationUser?)null);

        var result = await CreateLinker().SignInAsync(LoginInfo(email: null));

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.NoMatchingAccount, result.Outcome);
        await userManager.DidNotReceive().FindByEmailAsync(Arg.Any<string>());
    }

    [Fact]
    public async Task Tenant_Mismatch_Is_Rejected_Before_Any_Lookup()
    {
        var result = await CreateLinker().SignInAsync(LoginInfo(tenantId: Guid.NewGuid().ToString()));

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.TenantMismatch, result.Outcome);
        await userManager.DidNotReceive().FindByLoginAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Deactivated_User_Cannot_Sign_In_Through_Entra()
    {
        var user = User();
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns(user);
        userManager.IsLockedOutAsync(user).Returns(true);
        signInManager.CanSignInAsync(user).Returns(true);

        var result = await CreateLinker().SignInAsync(LoginInfo());

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.AccountUnavailable, result.Outcome);
        await signInManager.DidNotReceive().ExternalLoginSignInAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Failed_Link_Is_Not_Ignored()
    {
        var user = User();
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns((ApplicationUser?)null);
        userManager.FindByEmailAsync("ana@example.com").Returns(user);
        userManager.AddLoginAsync(user, Arg.Any<UserLoginInfo>()).Returns(IdentityResult.Failed(
            new IdentityError { Code = "Duplicate", Description = "Already linked" }));

        var result = await CreateLinker().SignInAsync(LoginInfo());

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.LinkFailed, result.Outcome);
        await signInManager.DidNotReceive().ExternalLoginSignInAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<bool>(), Arg.Any<bool>());
    }

    [Fact]
    public async Task Identity_Not_Allowed_Sign_In_Is_Reported_As_Unavailable()
    {
        var user = User();
        userManager.FindByLoginAsync(EntraIdAuthentication.Scheme, "entra-oid-1").Returns(user);
        userManager.IsLockedOutAsync(user).Returns(false);
        signInManager.CanSignInAsync(user).Returns(true);
        signInManager.ExternalLoginSignInAsync(
                EntraIdAuthentication.Scheme, "entra-oid-1", false, false)
            .Returns(SignInResult.NotAllowed);

        var result = await CreateLinker().SignInAsync(LoginInfo());

        Assert.False(result.Succeeded);
        Assert.Equal(EntraIdSignInOutcome.AccountUnavailable, result.Outcome);
    }
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace MyERP.Web.Configuration;

/// <summary>
/// Registers Microsoft Entra ID as an optional OpenID Connect sign-in provider.
/// The application keeps its existing Identity cookie; Entra only proves who
/// the user is, while local MyERP users and roles remain authoritative.
/// </summary>
public static class EntraIdAuthentication
{
    public const string Scheme = "EntraId";
    public const string DefaultCallbackPath = "/signin-oidc";

    public static IServiceCollection AddEntraIdAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration
            .GetSection(EntraIdSettings.SectionName)
            .Get<EntraIdSettings>() ?? new EntraIdSettings();

        settings.EnsureValid();
        if (!settings.Enabled)
        {
            return services;
        }

        var authority = settings.GetAuthority();

        services.AddAuthentication()
            .AddOpenIdConnect(Scheme, options =>
            {
                options.Authority = authority;
                options.ClientId = settings.ClientId;
                options.ClientSecret = settings.ClientSecret;
                options.CallbackPath = new PathString(settings.CallbackPath);

                options.ResponseType = OpenIdConnectResponseType.Code;
                options.ResponseMode = OpenIdConnectResponseMode.Query;
                options.UsePkce = true;
                options.RequireHttpsMetadata = true;

                // We only need the user's identity. No access/refresh tokens are
                // requested or stored, and the Identity cookie's idle timeout
                // continues to govern the application session.
                options.SaveTokens = false;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.UseTokenLifetime = false;
                options.MapInboundClaims = false;

                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("profile");
                options.Scope.Add("email");

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = authority,
                    ValidateAudience = true,
                    ValidAudience = settings.ClientId,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(2),
                    NameClaimType = ClaimTypes.Name
                };

                // The external identity is held in Identity's external cookie only
                // until AccountController exchanges it for the normal app cookie.
                options.SignInScheme = IdentityConstants.ExternalScheme;

                options.Events = new OpenIdConnectEvents
                {
                    OnTokenValidated = context =>
                    {
                        var identity = context.Principal?.Identity as ClaimsIdentity;
                        if (identity is null)
                        {
                            context.Fail("Microsoft Entra ID returned no identity.");
                            return Task.CompletedTask;
                        }

                        var tenantId = identity.FindFirst("tid")?.Value;
                        if (!string.Equals(tenantId, settings.TenantId, StringComparison.OrdinalIgnoreCase))
                        {
                            context.Fail("The Microsoft Entra ID token belongs to a different tenant.");
                            return Task.CompletedTask;
                        }

                        // Stable, immutable object id for this app registration.
                        var objectId = identity.FindFirst("oid")?.Value;
                        if (string.IsNullOrWhiteSpace(objectId))
                        {
                            context.Fail("The Microsoft Entra ID token has no object id (oid).");
                            return Task.CompletedTask;
                        }

                        if (identity.FindFirst(ClaimTypes.NameIdentifier) is null)
                        {
                            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, objectId));
                        }

                        if (identity.FindFirst(ClaimTypes.Name) is null)
                        {
                            var displayName = identity.FindFirst("name")?.Value
                                ?? identity.FindFirst("preferred_username")?.Value;
                            if (!string.IsNullOrWhiteSpace(displayName))
                            {
                                identity.AddClaim(new Claim(ClaimTypes.Name, displayName));
                            }
                        }

                        return Task.CompletedTask;
                    },
                    OnRemoteFailure = context =>
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("EntraId");

                        logger.LogWarning(
                            context.Failure,
                            "Microsoft Entra ID sign-in failed: {Message}",
                            context.Failure?.Message);

                        context.HandleResponse();
                        context.Response.Redirect("/Account/Login?externalError=true");
                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Infrastructure.Persistence;
using MyERP.Web.Configuration;
using MyERP.Web.ViewModels;

namespace MyERP.Web.Controllers;

public class AccountController : Controller
{
    /// <summary>Holds just the email address for "Remember me" — never a password.</summary>
    private const string RememberedEmailCookie = "erp_remembered_email";

    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly IAuthorizationService authorization;
    private readonly AuthSettings auth;
    private readonly EntraIdSettings entraId;
    private readonly EntraIdAccountLinker entraIdLinker;
    private readonly IAuditTrail audit;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        IAuthorizationService authorization,
        IOptions<AuthSettings> authOptions,
        IOptions<EntraIdSettings> entraIdOptions,
        EntraIdAccountLinker entraIdLinker,
        IAuditTrail audit)
    {
        this.signInManager = signInManager;
        this.userManager = userManager;
        this.authorization = authorization;
        auth = authOptions.Value;
        entraId = entraIdOptions.Value;
        this.entraIdLinker = entraIdLinker;
        this.audit = audit;
    }

    [AllowAnonymous]
    [HttpGet("/Account/Login")]
    public IActionResult Login(string? returnUrl = null, bool timedOut = false, bool sessionEnded = false, bool externalError = false)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Modules");
        }

        var rememberedEmail = Request.Cookies[RememberedEmailCookie];

        ViewData["TimedOut"] = timedOut;
        ViewData["SessionEnded"] = sessionEnded;
        ViewData["IdleMinutes"] = auth.IdleTimeoutMinutesClamped;
        ViewData["EntraIdEnabled"] = entraId.Enabled;
        ViewData["ExternalError"] = externalError;

        return View(new LoginViewModel
        {
            ReturnUrl = returnUrl,
            Email = rememberedEmail ?? string.Empty,
            RememberMe = !string.IsNullOrEmpty(rememberedEmail)
        });
    }

    [AllowAnonymous]
    [HttpPost("/Account/Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewData["IdleMinutes"] = auth.IdleTimeoutMinutesClamped;
        ViewData["EntraIdEnabled"] = entraId.Enabled;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByNameAsync(model.Email.Trim());
        var lockedOut = false;

        if (user is not null)
        {
            var check = user.IsAccessExpired(DateTime.UtcNow)
                ? Microsoft.AspNetCore.Identity.SignInResult.LockedOut
                : await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

            if (check.Succeeded)
            {
                var properties = new AuthenticationProperties { IsPersistent = model.RememberMe };
                if (model.RememberMe && auth.RememberedSessionsSkipIdleTimeout)
                {
                    properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(auth.RememberMeDaysClamped);
                }

                await signInManager.SignInWithClaimsAsync(user, properties, Array.Empty<System.Security.Claims.Claim>());

                if (model.RememberMe)
                {
                    RememberEmail(user.Email ?? model.Email.Trim());
                }
                else
                {
                    Response.Cookies.Delete(RememberedEmailCookie);
                }

                // Nobody is signalled as signed in on this request yet, so name the user explicitly.
                await audit.LogAsync(
                    "Signed in",
                    "User",
                    user.Id,
                    newValues: new { user.Email, model.RememberMe },
                    userId: user.Id,
                    userName: user.Email);

                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl);
                }

                return RedirectToAction("Index", "Modules");
            }

            lockedOut = check.IsLockedOut;
        }

        // One generic message for "no such user" and "wrong password", so the
        // form can't be used to find out which emails exist.
        ModelState.AddModelError(string.Empty, lockedOut
            ? "This account is locked or deactivated. Try again later, or ask an administrator."
            : "Invalid email or password.");

        // The audit log is for administrators, so it can say which of the two
        // it was even though the sign-in page deliberately doesn't. The
        // password is never recorded — only the email that was tried.
        await audit.LogAsync(
            "Sign-in failed",
            "User",
            user?.Id,
            newValues: new
            {
                Email = model.Email.Trim(),
                Reason = lockedOut ? "Account locked or deactivated" : "Invalid email or password"
            },
            userName: model.Email.Trim());

        model.Password = string.Empty;
        return View(model);
    }

    [AllowAnonymous]
    [HttpPost("/Account/EntraLogin")]
    [ValidateAntiForgeryToken]
    public IActionResult EntraLogin(string? returnUrl = null)
    {
        if (!entraId.Enabled)
        {
            return RedirectToAction(nameof(Login));
        }

        var redirectUri = Url.Action(nameof(EntraCallback), new { returnUrl });
        var properties = new AuthenticationProperties { RedirectUri = redirectUri };

        return Challenge(properties, EntraIdAuthentication.Scheme);
    }

    [AllowAnonymous]
    [HttpGet("/Account/EntraCallback")]
    public async Task<IActionResult> EntraCallback(string? returnUrl = null)
    {
        if (!entraId.Enabled)
        {
            return RedirectToAction(nameof(Login));
        }

        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            await audit.LogAsync(
                "Sign-in failed (Microsoft Entra ID)",
                "User",
                null,
                newValues: new { Reason = "No external login information" });

            return RedirectToAction(nameof(Login), new { externalError = true });
        }

        var result = await entraIdLinker.SignInAsync(info);

        // The short-lived external cookie has served its purpose either way.
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        if (!result.Succeeded)
        {
            await audit.LogAsync(
                "Sign-in failed (Microsoft Entra ID)",
                "User",
                result.User?.Id,
                newValues: new
                {
                    Email = result.Email,
                    Reason = result.Outcome.ToString()
                },
                userId: result.User?.Id,
                userName: result.Email);

            return RedirectToAction(nameof(Login), new { externalError = true });
        }

        var user = result.User!;

        await audit.LogAsync(
            "Signed in (Microsoft Entra ID)",
            "User",
            user.Id,
            newValues: new { user.Email },
            userId: user.Id,
            userName: user.Email);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Modules");
    }

    [HttpPost("/Account/Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await audit.LogAsync("Signed out", "User", User.GetUserId());
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    /// <summary>
    /// Where the browser script sends someone after the inactivity limit
    /// passes. Anonymous so it still works if the cookie already expired.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("/Account/TimedOut")]
    public async Task<IActionResult> TimedOut()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await audit.LogAsync("Signed out (inactivity)", "User", User.GetUserId());
        }

        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login), new { timedOut = true });
    }

    /// <summary>
    /// Where the browser sends someone after an administrator deactivated the
    /// account or its fixed access time expired. Anonymous so it still works
    /// after the cookie has been rejected; the message is deliberately generic.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("/Account/SessionEnded")]
    public async Task<IActionResult> SessionEnded()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await audit.LogAsync("Signed out (session ended)", "User", User.GetUserId());
        }

        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login), new { sessionEnded = true });
    }

    /// <summary>
    /// Called by the browser when the SignalR connection drops, to distinguish
    /// a brief network issue from a session that was actually ended.
    /// </summary>
    [HttpGet("/Account/SessionStatus")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult SessionStatus()
    {
        return NoContent();
    }

    /// <summary>
    /// Called by the browser script while the user is active so the server-side
    /// session doesn't lapse. Being authenticated is what renews the cookie;
    /// an expired session answers 401/redirect and the script signs out.
    /// </summary>
    [HttpGet("/Account/KeepAlive")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult KeepAlive()
    {
        return NoContent();
    }

    [AllowAnonymous]
    [HttpGet("/Account/AccessDenied")]
    public IActionResult AccessDenied()
    {
        return View(new StatusErrorViewModel
        {
            Code = 403,
            Title = "You don't have access to that",
            Message = "Your role doesn't include this page. If you think it should, ask an administrator.",
            Icon = "fa-solid fa-lock"
        });
    }

    [HttpGet("/Account/Profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        var displayName = User.GetDisplayName();
        IList<string> roles = user is null ? [] : await userManager.GetRolesAsync(user);

        var canAdmin = (await authorization.AuthorizeAsync(User, resource: null, policyName: AppPolicies.AdminOnly)).Succeeded;
        var canReports = (await authorization.AuthorizeAsync(User, resource: null, policyName: AppPolicies.ReportsAccess)).Succeeded;

        var sections = new List<UserProfileSectionViewModel>();

        var accessItems = new List<UserProfileLinkViewModel>();
        if (canAdmin)
        {
            accessItems.Add(new UserProfileLinkViewModel
            {
                Label = "Users",
                Description = "Who can sign in, and what each person can do.",
                Icon = "fa-solid fa-user-shield",
                Url = "/Admin/Users"
            });
        }
        accessItems.Add(new UserProfileLinkViewModel
        {
            Label = "Change password",
            Description = "Update the password for your own account.",
            Icon = "fa-solid fa-key",
            Url = "/Account/ChangePassword"
        });
        sections.Add(new UserProfileSectionViewModel
        {
            Title = "User & Access Management",
            Icon = "fa-solid fa-users-gear",
            Items = accessItems
        });

        if (canAdmin)
        {
            sections.Add(new UserProfileSectionViewModel
            {
                Title = "Security & Monitoring",
                Icon = "fa-solid fa-shield-halved",
                Items =
                [
                    new UserProfileLinkViewModel
                    {
                        Label = "Audit log",
                        Description = "Review who changed what and when.",
                        Icon = "fa-solid fa-clipboard-list",
                        Url = "/Admin/AuditLog"
                    }
                ]
            });
        }

        if (canReports)
        {
            sections.Add(new UserProfileSectionViewModel
            {
                Title = "Data Management",
                Icon = "fa-solid fa-database",
                Items =
                [
                    new UserProfileLinkViewModel
                    {
                        Label = "Reports",
                        Description = "Sales, inventory, pipeline, and customer reports.",
                        Icon = "fa-solid fa-chart-line",
                        Url = "/Reports"
                    }
                ]
            });
        }

        return View(new UserProfileViewModel
        {
            DisplayName = displayName,
            Email = user?.Email ?? User.Identity?.Name ?? string.Empty,
            Initial = string.IsNullOrEmpty(displayName) ? "?" : displayName[..1].ToUpperInvariant(),
            Role = roles.Count == 0 ? "No role" : string.Join(", ", roles),
            Sections = sections
        });
    }

    [HttpGet("/Account/ChangePassword")]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost("/Account/ChangePassword")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // Changing the password rotates the security stamp; refresh this
        // session instead of signing the user out.
        await signInManager.RefreshSignInAsync(user);
        await audit.LogAsync("Changed own password", "User", user.Id);

        TempData["Success"] = "Your password was changed.";
        return RedirectToAction("Index", "Modules");
    }

    private void RememberEmail(string email)
    {
        Response.Cookies.Append(RememberedEmailCookie, email, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            IsEssential = true
        });
    }
}

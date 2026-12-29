using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using MyERP.Application;
using MyERP.Application.Abstractions;
using MyERP.Application.Abstractions.Auditing;
using MyERP.Application.Abstractions.Security;
using MyERP.Application.Extensions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.Infrastructure;
using MyERP.Infrastructure.Idempotency;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Persistence.Auditing;
using MyERP.Infrastructure.Razor;
using MyERP.Infrastructure.Repository;
using MyERP.Infrastructure.Seeding;
using MyERP.Web.BackgroundServices;
using MyERP.Web.Configuration;
using MyERP.Web.Hubs;
using MyERP.Web.Mappings;

namespace MyERP.Web
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddPresentationLayer(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAutoMapper(typeof(ModuleNavigationProfile).Assembly); // register automapper only on presentation layer

            // ---------------------------------------------------------------
            // ASP.NET Core Identity + authorization.
            // Sign-in is a plain MVC AccountController, not Razor Pages and
            // not an Area, to keep the whole app on one consistent MVC shape.
            // ---------------------------------------------------------------
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.User.RequireUniqueEmail = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

            var authSettings = configuration
                .GetSection(AuthSettings.SectionName)
                .Get<AuthSettings>() ?? new AuthSettings();

            services.Configure<AuthSettings>(configuration.GetSection(AuthSettings.SectionName));

            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";

                // Exact inactivity is enforced in the browser; the cookie is the
                // server-side backstop one minute later.
                options.ExpireTimeSpan = TimeSpan.FromMinutes(authSettings.IdleTimeoutMinutesClamped + 1);
                options.SlidingExpiration = true;

                // Renew on every authenticated request for exact last-request
                // expiry, but keep Identity's security-stamp validator first.
                var existingValidate = options.Events.OnValidatePrincipal;
                options.Events.OnValidatePrincipal = async context =>
                {
                    if (existingValidate is not null)
                    {
                        await existingValidate(context);
                    }

                    if (context.Principal?.Identity?.IsAuthenticated != true)
                    {
                        return;
                    }

                    var validator = context.HttpContext.RequestServices
                        .GetRequiredService<AccountSessionValidator>();
                    var userId = context.Principal.GetUserId();
                    if (string.IsNullOrEmpty(userId)
                        || !await validator.IsSessionValidAsync(userId, context.HttpContext.RequestAborted))
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                        return;
                    }

                    var exempt = authSettings.RememberedSessionsSkipIdleTimeout
                        && context.Properties.IsPersistent;
                    if (!exempt)
                    {
                        context.ShouldRenew = true;
                    }
                };
            });

            services.Configure<SecurityStampValidatorOptions>(options =>
            {
                options.ValidationInterval = TimeSpan.FromMinutes(1);
            });

            // Instant "session ended" push for deactivation and expiry. The
            // browser also checks status when the connection drops; the cookie
            // validation above remains the authoritative fallback.
            services.AddSignalR();
            services.AddSingleton<IUserIdProvider, SessionUserIdProvider>();
            services.AddScoped<ISessionNotifier, SignalRSessionNotifier>();
            services.AddScoped<AccountSessionValidator>();
            services.AddHostedService<AccessExpirySweeper>();

            services.AddAuthorization(AppPolicies.Register);

            // Optional Microsoft Entra ID sign-in. Disabled unless the
            // EntraId section is switched on and fully configured.
            services.Configure<EntraIdSettings>(configuration.GetSection(EntraIdSettings.SectionName));
            services.AddEntraIdAuthentication(configuration);
            services.AddScoped<EntraIdAccountLinker>();

            var dataProtection = services.AddDataProtection().SetApplicationName("MyERP");
            var keyPath = configuration["DataProtection:KeyPath"];
            if (!string.IsNullOrWhiteSpace(keyPath))
            {
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
            }

            // JSON endpoints (the Terminal's checkout and quick-add) send the
            // antiforgery token in a header instead of a form field.
            services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

            return services;
        }

        public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services, IConfiguration configuration)
        {
            // MVC + Razor
            services.AddControllersWithViews(options =>
            {
                // Every unsafe method (POST/PUT/PATCH/DELETE) requires a token,
                // even if a controller forgets [ValidateAntiForgeryToken].
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            }).AddRazorOptions(options =>
            {
                options.ViewLocationExpanders.Add(new ModuleViewLocationExpander());
            });

            // Automatically register repositories
            services.Scan(scan => scan
            .FromAssemblyOf<InfraAssemblyMarker>()
            .AddClasses(classes => classes
                .Where(type => type.Name.EndsWith("Repository")))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

            // Open generic fallback: features without their own *Repository still get
            // IGenericRepository<TEntity>. The scan above skips it because the name of
            // the open generic is "GenericRepository`1", which does not end in "Repository".
            // Closed registrations from the scan (e.g. IGenericRepository<Category> ->
            // CategoryRepository) still win over this one.
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

            // Idempotency keys share the request's DbContext (and so its transaction).
            services.AddScoped<IIdempotencyStore, IdempotencyStore>();
            services.AddScoped<IChangeTrackerResetter, ChangeTrackerResetter>();

            // Audit trail: automatic business-record logging plus explicit events.
            services.AddHttpContextAccessor();
            services.AddScoped<AuditLogWriter>();
            services.AddScoped<IAuditTrail, AuditTrail>();
            services.AddScoped<AuditSaveChangesInterceptor>();

            // Development/staging seeders; run explicitly with the --seed flag.
            services.Scan(scan => scan
                .FromAssemblyOf<InfraAssemblyMarker>()
                .AddClasses(classes => classes.AssignableTo<ISeeder>())
                .AsImplementedInterfaces()
                .WithScopedLifetime());

            services.AddScoped<DatabaseSeeder>();
            services.AddScoped<AdminBootstrapper>();

            return services;
        }

        public static IServiceCollection AddApplicationLayer(this IServiceCollection services, IConfiguration configuration)
        {
            // Automatically register Application services
            services.Scan(scan => scan
                .FromAssemblyOf<ApplicationLayerMarker>()
                .AddClasses(classes => classes
                    .Where(type => type.Name.EndsWith("Service")))
                .AsImplementedInterfaces()
                .WithScopedLifetime());

            // Domain services: business rules that need a repository (e.g. unique names)
            services.Scan(scan => scan
                .FromAssemblyOf<CategoryDomainService>()
                .AddClasses(classes => classes
                    .Where(type => type.Name.EndsWith("DomainService")))
                .AsSelf()
                .WithScopedLifetime());

            // CQRS: MediatR + pipeline behaviors (idempotency). Handlers are found
            // automatically; a new feature only needs its handler class.
            services.AddApplicationMessaging();

            return services;
        }
    }
}

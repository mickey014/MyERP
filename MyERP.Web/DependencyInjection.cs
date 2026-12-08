using Microsoft.AspNetCore.Identity;
using MyERP.Application;
using MyERP.Application.Abstractions;
using MyERP.Application.Extensions;
using MyERP.Domain.RepositoryInterface;
using MyERP.Domain.Services;
using MyERP.Infrastructure;
using MyERP.Infrastructure.Idempotency;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Razor;
using MyERP.Infrastructure.Repository;
using MyERP.Infrastructure.Seeding;
using MyERP.Web.Mappings;

namespace MyERP.Web
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddPresentationLayer(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAutoMapper(typeof(ModuleNavigationProfile).Assembly); // register automapper only on presentation layer

            // ---------------------------------------------------------------
            // ASP.NET Core Identity
            // Registered now so the schema and services exist from day one.
            // Login/registration MVC controllers and views (Step 14 -
            // Authorization in the build plan) will sit under Controllers/,
            // not Razor Pages and not an Area, to keep the whole app on one
            // consistent MVC + Modules architecture.
            // ---------------------------------------------------------------
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.SignIn.RequireConfirmedAccount = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // JSON endpoints (the Terminal's checkout and quick-add) send the
            // antiforgery token in a header instead of a form field.
            services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

            return services;
        }

        public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services, IConfiguration configuration)
        {
            // MVC + Razor
            services.AddControllersWithViews().AddRazorOptions(options =>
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

            // Development/staging seeders; run explicitly with the --seed flag.
            services.Scan(scan => scan
                .FromAssemblyOf<InfraAssemblyMarker>()
                .AddClasses(classes => classes.AssignableTo<ISeeder>())
                .AsImplementedInterfaces()
                .WithScopedLifetime());

            services.AddScoped<DatabaseSeeder>();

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

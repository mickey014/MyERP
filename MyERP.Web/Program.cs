using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Common;
using MyERP.Domain.Security;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Persistence.Auditing;
using MyERP.Infrastructure.Seeding;
using MyERP.Web.Hubs;

namespace MyERP.Web
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // One business clock for the whole app — see Domain/Common/BusinessTime.cs.
            // An unknown id stops the app here instead of quietly shifting every date.
            BusinessTime.Configure(builder.Configuration["Application:TimeZoneId"]);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' wat not found in appsettings.json");

            builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
                options
                    .UseSqlServer(connectionString)
                    .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));

            builder.Services.AddPresentationLayer(builder.Configuration);
            builder.Services.AddInfrastructureLayer(builder.Configuration);
            builder.Services.AddApplicationLayer(builder.Configuration);

            var app = builder.Build();

            // One-time Production administrator bootstrap:
            // `dotnet MyERP.Web.dll --bootstrap-admin`. It never starts the web host.
            if (args.Contains("--bootstrap-admin", StringComparer.OrdinalIgnoreCase))
            {
                if (!app.Environment.IsProduction())
                {
                    app.Logger.LogWarning(
                        "Administrator bootstrap is only allowed in Production. Current environment: {Environment}.",
                        app.Environment.EnvironmentName);

                    Environment.ExitCode = 1;
                    return;
                }

                using var scope = app.Services.CreateScope();
                var bootstrapper = scope.ServiceProvider.GetRequiredService<AdminBootstrapper>();
                var bootstrapEmail = app.Configuration["Bootstrap:AdminEmail"];
                var result = await bootstrapper.BootstrapAsync(
                    bootstrapEmail,
                    app.Configuration["Bootstrap:AdminPassword"]);

                if (!result.Succeeded)
                {
                    app.Logger.LogError(
                        "Administrator bootstrap failed: {Error}", result.Error);

                    Environment.ExitCode = 1;
                    return;
                }

                // Production logging defaults to Warning, so report the success
                // explicitly instead of relying on the Information-level log.
                Console.WriteLine(
                    "Administrator bootstrap completed for {0}.",
                    string.IsNullOrWhiteSpace(bootstrapEmail)
                        ? SystemAccounts.SuperAdminEmail
                        : bootstrapEmail.Trim());
                return;
            }

            // Explicit seeding command: `dotnet run --project MyERP.Web -- --seed`.
            // It only runs in Development or Staging and never starts the web host.
            if (args.Contains("--seed", StringComparer.OrdinalIgnoreCase))
            {
                if (!app.Environment.IsDevelopment() && !app.Environment.IsStaging())
                {
                    app.Logger.LogWarning(
                        "Seeding is only allowed in Development or Staging. Current environment: {Environment}.",
                        app.Environment.EnvironmentName);

                    Environment.ExitCode = 1;
                    return;
                }

                using var scope = app.Services.CreateScope();
                var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
                await seeder.SeedAsync();

                return;
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Error/500");
                app.UseHsts();
            }
            else
            {
                app.UseDeveloperExceptionPage();
            }

            // 404 / 403 / etc. with no body of their own get the friendly page
            // from ErrorController instead of the browser's blank default.
            app.UseStatusCodePagesWithReExecute("/Error/{0}");

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            // Static files (CSS, JS, fonts, images) must be reachable without a
            // session; otherwise FallbackPolicy challenges them and the browser
            // receives the login page HTML instead of the stylesheet/script.
            app.MapStaticAssets().AllowAnonymous();
            app.MapHub<SessionHub>("/hubs/session").RequireAuthorization();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}

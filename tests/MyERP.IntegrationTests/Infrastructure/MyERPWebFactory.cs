using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Persistence.Auditing;
using MyERP.Web;

namespace MyERP.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real <c>MyERP.Web</c> pipeline but swaps the SQL Server
/// <see cref="ApplicationDbContext"/> for a private EF Core InMemory database.
///
/// InMemory (not SQLite) is deliberate: the read-side repositories use
/// <c>SumAsync</c> over <c>decimal</c>, which SQLite cannot translate.
/// </summary>
public class MyERPWebFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// <c>Program</c> reads the connection string before <c>Build()</c> and
    /// throws when it is missing, so a dummy value must exist for the host to
    /// start. The SQL Server registration it configures is removed below.
    /// </summary>
    private const string DummyConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=MyERP.IntegrationTests;Trusted_Connection=True;";

    /// <summary>The first Administrator created by <c>IdentitySeeder</c> in tests.</summary>
    public const string AdminEmail = "admin@businesserp.local";

    /// <summary>Matches the Development fallback used by <c>IdentitySeeder</c>.</summary>
    public const string AdminPassword = "Admin#12345";

    private readonly string databaseName = $"MyERP.IntegrationTests.{Guid.NewGuid():N}";

    static MyERPWebFactory()
    {
        // Environment variables are read by WebApplicationBuilder before the
        // factory's service overrides run.
        ConfigureTestEnvironment();
    }

    public MyERPWebFactory()
    {
        ConfigureTestEnvironment();
    }

    private static void ConfigureTestEnvironment()
    {
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            DummyConnectionString);
        Environment.SetEnvironmentVariable("Seed__AdminEmail", AdminEmail);
        Environment.SetEnvironmentVariable("Seed__AdminPassword", AdminPassword);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            // Remove every trace of the relational registration made by
            // Program.cs / AddDbContext before replacing it.
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

            services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
                options
                    .UseInMemoryDatabase(databaseName)
                    .AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>()));
        });
    }
}

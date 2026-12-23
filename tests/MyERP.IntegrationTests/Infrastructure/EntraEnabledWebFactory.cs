using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MyERP.IntegrationTests.Infrastructure;

/// <summary>
/// Real pipeline with Microsoft Entra ID sign-in switched on, so tests can
/// check the login page renders the provider button without contacting Entra.
/// </summary>
public sealed class EntraEnabledWebFactory : MyERPWebFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.UseSetting("EntraId:Enabled", "true");
        builder.UseSetting("EntraId:TenantId", "11111111-1111-1111-1111-111111111111");
        builder.UseSetting("EntraId:ClientId", "22222222-2222-2222-2222-222222222222");
        builder.UseSetting("EntraId:ClientSecret", "integration-test-secret");
    }
}

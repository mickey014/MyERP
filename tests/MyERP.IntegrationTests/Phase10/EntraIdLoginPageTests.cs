using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using MyERP.IntegrationTests.Infrastructure;

namespace MyERP.IntegrationTests.Phase10;

public class EntraIdLoginPageTests : IClassFixture<EntraEnabledWebFactory>
{
    private readonly EntraEnabledWebFactory factory;

    public EntraIdLoginPageTests(EntraEnabledWebFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task Enabled_Login_Page_Renders_Microsoft_Sign_In_Button()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("http://localhost")
        });

        var response = await client.GetAsync("/Account/Login");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Sign in with Microsoft", html);
        Assert.Contains("microsoft-logo", html);
        Assert.Contains("/Account/EntraLogin", html);
    }
}

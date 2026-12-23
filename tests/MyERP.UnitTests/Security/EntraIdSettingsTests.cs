using MyERP.Web.Configuration;

namespace MyERP.UnitTests.Security;

public class EntraIdSettingsTests
{
    private static EntraIdSettings Valid() => new()
    {
        Enabled = true,
        TenantId = Guid.NewGuid().ToString(),
        ClientId = Guid.NewGuid().ToString(),
        ClientSecret = "not-a-real-secret"
    };

    [Fact]
    public void Disabled_Settings_Do_Not_Require_Azure_Values()
    {
        var settings = new EntraIdSettings { Enabled = false };

        settings.EnsureValid();
    }

    [Fact]
    public void Enabled_Settings_With_Valid_Values_Pass()
    {
        var settings = Valid();

        settings.EnsureValid();
        Assert.Equal(
            $"https://login.microsoftonline.com/{settings.TenantId}/v2.0",
            settings.GetAuthority());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void Enabled_Settings_Reject_Invalid_Tenant(string tenantId)
    {
        var settings = Valid();
        settings.TenantId = tenantId;

        Assert.Throws<InvalidOperationException>(settings.EnsureValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void Enabled_Settings_Reject_Invalid_Client_Id(string clientId)
    {
        var settings = Valid();
        settings.ClientId = clientId;

        Assert.Throws<InvalidOperationException>(settings.EnsureValid);
    }

    [Fact]
    public void Enabled_Settings_Require_Client_Secret()
    {
        var settings = Valid();
        settings.ClientSecret = "";

        Assert.Throws<InvalidOperationException>(settings.EnsureValid);
    }

    [Fact]
    public void Enabled_Settings_Require_Https_Instance()
    {
        var settings = Valid();
        settings.Instance = "http://login.microsoftonline.com/";

        Assert.Throws<InvalidOperationException>(settings.EnsureValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("signin-oidc")]
    [InlineData("https://example.com/signin-oidc")]
    public void Enabled_Settings_Require_Relative_Callback_Path(string path)
    {
        var settings = Valid();
        settings.CallbackPath = path;

        Assert.Throws<InvalidOperationException>(settings.EnsureValid);
    }
}

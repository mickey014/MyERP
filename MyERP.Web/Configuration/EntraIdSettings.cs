namespace MyERP.Web.Configuration;

/// <summary>
/// Bound from the "EntraId" section of configuration. Disabled by default so
/// local development, tests and installations without Entra ID keep working
/// with local MyERP passwords only.
/// </summary>
public class EntraIdSettings
{
    public const string SectionName = "EntraId";

    public bool Enabled { get; set; }

    public string Instance { get; set; } = "https://login.microsoftonline.com/";

    public string TenantId { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string ClientSecret { get; set; } = string.Empty;

    public string CallbackPath { get; set; } = EntraIdAuthentication.DefaultCallbackPath;

    public string GetAuthority()
    {
        return $"{Instance.TrimEnd('/')}/{TenantId}/v2.0";
    }

    /// <summary>
    /// Fails fast at startup when Entra sign-in is switched on but incomplete,
    /// rather than throwing on the first sign-in attempt.
    /// </summary>
    public void EnsureValid()
    {
        if (!Enabled)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Instance)
            || !Uri.TryCreate(Instance, UriKind.Absolute, out var instanceUri)
            || instanceUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "EntraId:Instance must be an absolute HTTPS URL when Entra ID sign-in is enabled.");
        }

        if (!Guid.TryParse(TenantId, out _))
        {
            throw new InvalidOperationException(
                "EntraId:TenantId must be the Microsoft Entra tenant GUID when Entra ID sign-in is enabled.");
        }

        if (string.IsNullOrWhiteSpace(ClientId) || !Guid.TryParse(ClientId, out _))
        {
            throw new InvalidOperationException(
                "EntraId:ClientId must be the application (client) GUID when Entra ID sign-in is enabled.");
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException(
                "EntraId:ClientSecret is required when Entra ID sign-in is enabled. " +
                "Set it in user-secrets for local development or a Key Vault reference in Azure.");
        }

        if (string.IsNullOrWhiteSpace(CallbackPath) || !CallbackPath.StartsWith('/'))
        {
            throw new InvalidOperationException(
                "EntraId:CallbackPath must be an absolute path starting with '/'.");
        }
    }
}

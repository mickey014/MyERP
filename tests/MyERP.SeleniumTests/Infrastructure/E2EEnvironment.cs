namespace MyERP.SeleniumTests.Infrastructure;

/// <summary>
/// How the browser suite is switched on. The tests never start the app
/// themselves — they drive an already-running instance, so a missing
/// environment variable means "skip", not "fail". The suite is gated as a
/// real-data gate (including the read-only Reports check), hence
/// <c>MYERP_E2E_WRITES=1</c> is required as well.
/// </summary>
public static class E2EEnvironment
{
    /// <summary>Set <c>MYERP_E2E=1</c> to enable the browser journeys.</summary>
    public static bool IsEnabled =>
        Environment.GetEnvironmentVariable("MYERP_E2E") == "1";

    /// <summary>Set <c>MYERP_E2E_WRITES=1</c> (as well) to run journeys that create data.</summary>
    public static bool WritesEnabled =>
        IsEnabled && Environment.GetEnvironmentVariable("MYERP_E2E_WRITES") == "1";

    /// <summary>Base URL of the running app; defaults to the <c>http</c> launch profile.</summary>
    public static string BaseUrl =>
        (Environment.GetEnvironmentVariable("MYERP_E2E_BASE_URL") ?? "http://localhost:5164")
        .TrimEnd('/');

    /// <summary>"chrome" (default) or "edge".</summary>
    public static string Browser =>
        (Environment.GetEnvironmentVariable("MYERP_E2E_BROWSER") ?? "chrome")
        .Trim()
        .ToLowerInvariant();

    /// <summary>Email used to sign in for the browser journeys; defaults to the seeded administrator.</summary>
    public static string Email =>
        Environment.GetEnvironmentVariable("MYERP_E2E_EMAIL") ?? "admin@businesserp.local";

    /// <summary>Password used to sign in for the browser journeys; defaults to the seeded administrator password.</summary>
    public static string Password =>
        Environment.GetEnvironmentVariable("MYERP_E2E_PASSWORD") ?? "Admin#12345";

    public static string? WriteSkipReason =>
        !IsEnabled
            ? "Set MYERP_E2E=1 (and start the app) to run browser tests."
            : !WritesEnabled
                ? "Set MYERP_E2E_WRITES=1 to run browser tests that create data."
                : null;
}

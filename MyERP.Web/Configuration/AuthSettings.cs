namespace MyERP.Web.Configuration;

/// <summary>Bound from the "Auth" section of configuration (appsettings/user secrets).</summary>
public class AuthSettings
{
    public const string SectionName = "Auth";

    /// <summary>Minutes without activity before a user is signed out. Default 3.</summary>
    public int IdleTimeoutMinutes { get; set; } = 3;

    /// <summary>How many days a remembered sign-in lasts when exempted from idle timeout.</summary>
    public int RememberMeDays { get; set; } = 14;

    /// <summary>
    /// Off by default: remembered sessions still obey the inactivity timeout.
    /// Turn on only if remembered devices should skip the timeout.
    /// </summary>
    public bool RememberedSessionsSkipIdleTimeout { get; set; }

    public int IdleTimeoutMinutesClamped => Math.Clamp(IdleTimeoutMinutes, 1, 240);

    public int RememberMeDaysClamped => Math.Clamp(RememberMeDays, 1, 90);
}

namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>Per-user preferences of the desktop app.</summary>
public sealed record AppSettings
{
    public AppThemePreference Theme { get; init; } = AppThemePreference.System;

    /// <summary>True once the first-run wizard was completed.</summary>
    public bool FirstRunCompleted { get; init; }

    /// <summary>Admin account suggested in wizards (name only, never a password).</summary>
    public string? DefaultAdminAccount { get; init; }

    /// <summary>UI language code ("en", "es", "ru"); null follows the Windows display language.</summary>
    public string? Language { get; init; }

    /// <summary>
    /// Show a notification when StartAsAdmin starts the programs at logon (default on, also for settings files
    /// written before this option existed). Programs that fail to start are always notified.
    /// </summary>
    public bool NotifyAtLogon { get; init; } = true;
}

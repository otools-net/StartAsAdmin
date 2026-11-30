namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Something the app opens right after start-up.</summary>
public enum StartAction
{
    None,

    /// <summary>The first-run wizard, resumed at the administrator-rights step (after the elevated restart).</summary>
    FirstRunWizard,

    /// <summary>The first-run wizard from its first step (after a language change on that step).</summary>
    FirstRunWizardWelcome,
}

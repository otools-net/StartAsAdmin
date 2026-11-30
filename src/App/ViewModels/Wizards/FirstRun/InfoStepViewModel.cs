namespace Otools.Net.StartAsAdmin.App.ViewModels.Wizards.FirstRun;

/// <summary>A read-only step with explanatory paragraphs.</summary>
public sealed class InfoStepViewModel(string title, string description, IReadOnlyList<string> paragraphs) : WizardStepViewModel
{
    public override string Title { get; } = title;

    public override string Description { get; } = description;

    public IReadOnlyList<string> Paragraphs { get; } = paragraphs;

    public static InfoStepViewModel Welcome() => new(
        "Welcome",
        "StartAsAdmin starts your admin tools at logon without asking for the admin password.",
        [
            "You normally sign in with a standard account. Programs such as hardware monitors or fan controllers need administrator rights, so Windows asks for the Admin password at every logon.",
            "StartAsAdmin fixes that: a small Windows service starts those programs for you, already elevated, so no prompt appears.",
            "This wizard takes about two minutes. You can run it again any time from Settings.",
        ]);

    public static InfoStepViewModel HowItWorks() => new(
        "How it works",
        "What happens at every logon, and what you will be asked now.",
        [
            "1. The StartAsAdmin service runs in the background as SYSTEM, installed in Program Files.",
            "2. It stores the Admin account's password encrypted, readable only by SYSTEM. The password is never shown again.",
            "3. When you sign in, it waits each program's delay and starts it as the Admin account, elevated, on your desktop. Tray icons appear as usual.",
            "4. Windows asks for the Admin password only now, while you configure StartAsAdmin, never at logon.",
            "Safety: only an administrator can change the task list, and programs that a standard user could replace are blocked unless you allow them.",
        ]);

    public static InfoStepViewModel Done() => new(
        "Done",
        "StartAsAdmin is ready.",
        [
            "Sign out and back in to see your programs start without a prompt.",
            "Managed tasks: add, edit, test or reorder programs.",
            "Startup entries: see everything else that starts with Windows and turn items off.",
            "Dashboard: how long each program took to start after logon.",
        ]);
}

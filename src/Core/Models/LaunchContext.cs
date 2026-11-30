namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Information about the logon session a task is started in.</summary>
/// <param name="SessionId">Windows session id of the signed-in user.</param>
/// <param name="LogonTime">When the user signed in (or when the test run was requested).</param>
/// <param name="Trigger">Why the task is started.</param>
public sealed record LaunchContext(int SessionId, DateTimeOffset LogonTime, LaunchTrigger Trigger);

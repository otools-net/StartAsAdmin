namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>Facts about this run of the app, fixed at start-up.</summary>
/// <param name="InteractiveUserSid">The signed-in user whose startup entries are shown (not the Admin account).</param>
/// <param name="ProcessAccountName">Account the app runs as (the Admin account when elevated over-the-shoulder).</param>
/// <param name="IsElevated">True when the app has administrator rights (editing allowed).</param>
/// <param name="StartAction">What to open after start-up.</param>
public sealed record AppSession(string InteractiveUserSid, string ProcessAccountName, bool IsElevated, StartAction StartAction);

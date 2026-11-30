namespace Otools.Net.StartAsAdmin.Infrastructure.Ipc;

/// <summary>Who is calling the service through the pipe.</summary>
/// <param name="UserName">Account name of the client process.</param>
/// <param name="IsElevatedAdministrator">True when the client runs with a full administrator token.</param>
/// <param name="SessionId">Windows session of the client process (used for test runs).</param>
public sealed record PipeClientIdentity(string UserName, bool IsElevatedAdministrator, int SessionId);

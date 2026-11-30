namespace Otools.Net.StartAsAdmin.Core.Ipc;

// Small payload records grouped in one file on purpose: they are pure data contracts of the pipe protocol.

/// <summary>Payload of <see cref="PipeCommand.SetCredential"/>.</summary>
public sealed record CredentialPayload(string AccountName, string Password);

/// <summary>Payload of commands that only need an id.</summary>
public sealed record TaskIdPayload(Guid TaskId);

/// <summary>Payload of commands that only need an account name.</summary>
public sealed record AccountPayload(string AccountName);

/// <summary>Payload of history queries.</summary>
public sealed record CountPayload(int MaxCount);

/// <summary>Payload of <see cref="PipeCommand.CheckExecutable"/>.</summary>
public sealed record ExecutablePayload(string ExecutablePath);

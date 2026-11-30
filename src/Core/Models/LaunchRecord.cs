using System.Text.Json.Serialization;

namespace Otools.Net.StartAsAdmin.Core.Models;

/// <summary>Outcome and timings of one start of a managed task, shown on the dashboard.</summary>
public sealed record LaunchRecord
{
    public long Id { get; init; }

    public required Guid TaskId { get; init; }

    public required string TaskName { get; init; }

    public LaunchTrigger Trigger { get; init; }

    public int SessionId { get; init; }

    public DateTimeOffset LogonTime { get; init; }

    /// <summary>Logon time plus the task delay.</summary>
    public DateTimeOffset ScheduledTime { get; init; }

    /// <summary>When the process was created. Null when the launch failed.</summary>
    public DateTimeOffset? StartedTime { get; init; }

    /// <summary>When the process became ready for input (or the start time for programs without UI).</summary>
    public DateTimeOffset? ReadyTime { get; init; }

    public int? ProcessId { get; init; }

    public bool Succeeded { get; init; }

    public string? ErrorMessage { get; init; }

    /// <summary>Time from process creation until it was ready for input.</summary>
    [JsonIgnore]
    public TimeSpan? StartDuration => ReadyTime - StartedTime;

    /// <summary>Time from logon until the program was ready.</summary>
    [JsonIgnore]
    public TimeSpan? TimeSinceLogon => ReadyTime - LogonTime;

    /// <summary>Creates a record for a launch that did not produce a process.</summary>
    public static LaunchRecord Failed(ManagedTask task, LaunchContext context, string error) => new()
    {
        TaskId = task.Id,
        TaskName = task.Name,
        Trigger = context.Trigger,
        SessionId = context.SessionId,
        LogonTime = context.LogonTime,
        ScheduledTime = context.LogonTime + task.Delay,
        Succeeded = false,
        ErrorMessage = error,
    };
}

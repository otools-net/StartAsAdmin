using Otools.Net.StartAsAdmin.Infrastructure.Desktop;

namespace Otools.Net.StartAsAdmin.App.Services;

/// <summary>What a starting copy of the app does about other copies in the same session.</summary>
public enum InstanceDecision
{
    /// <summary>Open the window. <see cref="InstanceClaim.Listener"/> is set when this copy owns the signal.</summary>
    Run,

    /// <summary>Another copy was asked to show its window: exit without a word.</summary>
    OtherCopyShown,

    /// <summary>Another copy runs but cannot be reached: tell the user, then exit.</summary>
    OtherCopyUnreachable,
}

public sealed record InstanceClaim(InstanceDecision Decision, IAppInstanceListener? Listener = null);

/// <summary>
/// One window per session: a second start brings the running copy forward (also out of the notification area)
/// instead of opening another window.
/// </summary>
public static class SingleInstanceGate
{
    /// <summary>How long a restarted copy waits for the copy that restarted it to exit.</summary>
    public static readonly TimeSpan RestartWait = TimeSpan.FromSeconds(10);

    public static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);

    /// <param name="channel">The named signal.</param>
    /// <param name="isRestart">
    /// Started by "Restart as administrator" or a language change. The old copy is still closing, so this copy
    /// waits for it instead of bringing it forward, and opens anyway if it does not close in time.
    /// </param>
    /// <param name="isElevated">This copy runs as administrator (see <see cref="IAppInstanceChannel.IsOtherCopyRunning"/>).</param>
    /// <param name="restartWait">Normally <see cref="RestartWait"/>.</param>
    /// <param name="pollInterval">Normally <see cref="PollInterval"/>.</param>
    public static async Task<InstanceClaim> ClaimAsync(IAppInstanceChannel channel, bool isRestart, bool isElevated, TimeSpan restartWait, TimeSpan pollInterval)
    {
        ArgumentNullException.ThrowIfNull(channel);
        var deadline = DateTime.UtcNow + (isRestart ? restartWait : TimeSpan.Zero);
        while (true)
        {
            if (channel.TryClaim() is { } listener)
            {
                return new InstanceClaim(InstanceDecision.Run, listener);
            }

            if (DateTime.UtcNow >= deadline)
            {
                break;
            }

            await Task.Delay(pollInterval);
        }

        // A restart must not end with no window at all: open without owning the signal.
        // An administrator copy does not give way to a name that no StartAsAdmin process stands behind.
        if (isRestart || (isElevated && !channel.IsOtherCopyRunning()))
        {
            return new InstanceClaim(InstanceDecision.Run);
        }

        return channel.SignalOtherCopy() switch
        {
            InstanceSignalResult.Signalled => new InstanceClaim(InstanceDecision.OtherCopyShown),
            InstanceSignalResult.AccessDenied => new InstanceClaim(InstanceDecision.OtherCopyUnreachable),
            // The other copy closed meanwhile: this one takes its place.
            _ => new InstanceClaim(InstanceDecision.Run, channel.TryClaim()),
        };
    }
}

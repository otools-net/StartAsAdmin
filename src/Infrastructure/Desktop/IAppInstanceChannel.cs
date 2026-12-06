namespace Otools.Net.StartAsAdmin.Infrastructure.Desktop;

/// <summary>
/// Lets one copy of the app per sign-in session own a named signal, and later copies ask that copy to show its
/// window (see <see cref="AppInstanceChannel"/>).
/// </summary>
public interface IAppInstanceChannel
{
    /// <summary>Creates the signal. Null when another copy already owns it.</summary>
    IAppInstanceListener? TryClaim();

    /// <summary>Asks the copy that owns the signal to show its window.</summary>
    InstanceSignalResult SignalOtherCopy();

    /// <summary>
    /// True when another StartAsAdmin process runs in this session. A standard user can create the signal's name
    /// before an administrator copy starts; this check keeps such a name from stopping the administrator copy.
    /// </summary>
    bool IsOtherCopyRunning();
}

/// <summary>The signal owned by this copy. Disposing it lets the next copy own it.</summary>
public interface IAppInstanceListener : IDisposable
{
    /// <summary>Calls <paramref name="onShowRequested"/> (on a thread-pool thread) each time another copy signals.</summary>
    void Listen(Action onShowRequested);
}

public enum InstanceSignalResult
{
    /// <summary>The other copy got the signal.</summary>
    Signalled,

    /// <summary>No copy owns the signal (any more), or the name belongs to another kind of object.</summary>
    NotFound,

    /// <summary>The signal exists but this copy may not use it, for example a copy that runs as another account.</summary>
    AccessDenied,
}

using Otools.Net.StartAsAdmin.App.Resources;
using Otools.Net.StartAsAdmin.Core.Ipc;

namespace Otools.Net.StartAsAdmin.App.ViewModels;

/// <summary>Decides which exceptions are "expected" service problems and how to describe them.</summary>
public static class ServiceErrors
{
    /// <summary>True for errors the UI should show as a message instead of crashing.</summary>
    public static bool IsExpected(Exception exception) => exception is ServiceUnavailableException or PipeCommandException
        or InvalidOperationException or UnauthorizedAccessException or IOException or TimeoutException;

    public static string Describe(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception switch
        {
            UnauthorizedAccessException => Strings.Error_AccessDenied,
            _ => exception.Message,
        };
    }
}

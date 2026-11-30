namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>The StartAsAdmin service could not be reached (not installed, stopped, or not trusted).</summary>
public sealed class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException()
    {
    }

    public ServiceUnavailableException(string message)
        : base(message)
    {
    }

    public ServiceUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

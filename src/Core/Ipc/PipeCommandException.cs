namespace Otools.Net.StartAsAdmin.Core.Ipc;

/// <summary>The service rejected or failed a command; the message is meant for the user.</summary>
public sealed class PipeCommandException : Exception
{
    public PipeCommandException()
    {
    }

    public PipeCommandException(string message)
        : base(message)
    {
    }

    public PipeCommandException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

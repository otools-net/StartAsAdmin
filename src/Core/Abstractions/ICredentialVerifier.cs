namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Checks that an account name and password are valid before they are stored.</summary>
public interface ICredentialVerifier
{
    /// <summary>Returns null when the credentials are valid, otherwise a readable error.</summary>
    string? Verify(string accountName, string password);
}

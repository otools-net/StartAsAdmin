namespace Otools.Net.StartAsAdmin.Core.Abstractions;

/// <summary>Encrypted storage of account passwords. Only the service reads passwords back.</summary>
public interface ICredentialVault
{
    void Save(string accountName, string password);

    bool Contains(string accountName);

    /// <summary>Returns the stored password or null when the account is unknown.</summary>
    string? TryGetPassword(string accountName);

    bool Remove(string accountName);

    IReadOnlyList<string> GetAccountNames();

    /// <summary>Diagnostic text about the storage as seen by the calling thread (location, readability). Never secrets.</summary>
    string DescribeStorage();
}

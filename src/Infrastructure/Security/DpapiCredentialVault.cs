using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Ipc;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Storage;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>
/// Stores passwords encrypted with DPAPI (CurrentUser scope). The service runs as SYSTEM, so only
/// SYSTEM can decrypt them; the file additionally lives in a SYSTEM-only folder.
/// </summary>
public sealed class DpapiCredentialVault(string filePath) : ICredentialVault
{
    private static readonly byte[] _entropy = "Otools.Net.StartAsAdmin.Credentials.v1"u8.ToArray();

    private readonly Lock _sync = new();

    public void Save(string accountName, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
        ArgumentNullException.ThrowIfNull(password);
        lock (_sync)
        {
            var credentials = Load();
            credentials[KeyOf(accountName)] = new StoredCredential(accountName.Trim(), Protect(password));
            Store(credentials);
        }
    }

    public bool Contains(string accountName)
    {
        lock (_sync)
        {
            return Load().ContainsKey(KeyOf(accountName));
        }
    }

    public string? TryGetPassword(string accountName)
    {
        lock (_sync)
        {
            return Load().TryGetValue(KeyOf(accountName), out var stored) ? Unprotect(stored.ProtectedPassword) : null;
        }
    }

    public bool Remove(string accountName)
    {
        lock (_sync)
        {
            var credentials = Load();
            var removed = credentials.Remove(KeyOf(accountName));
            if (removed)
            {
                Store(credentials);
            }

            return removed;
        }
    }

    public IReadOnlyList<string> GetAccountNames()
    {
        lock (_sync)
        {
            return Load().Values.Select(c => c.AccountName).Order(StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    public string DescribeStorage()
    {
        string identity;
        using (var current = WindowsIdentity.GetCurrent())
        {
            identity = $"{current.Name}, impersonating: {current.ImpersonationLevel != TokenImpersonationLevel.None}";
        }

        var directory = Path.GetDirectoryName(filePath) ?? filePath;
        string readable;
        try
        {
            readable = $"{File.ReadAllBytes(filePath).Length} bytes readable";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            readable = $"{ex.GetType().Name}: {ex.Message}";
        }

        return $"Vault '{filePath}' (folder exists: {Directory.Exists(directory)}, file exists: {File.Exists(filePath)}, {readable}); thread identity {identity}.";
    }

    private static string KeyOf(string accountName) => AccountName.Parse(accountName).ToKey();

    private static string Protect(string password) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), _entropy, DataProtectionScope.CurrentUser));

    private static string Unprotect(string protectedPassword) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedPassword), _entropy, DataProtectionScope.CurrentUser));

    /// <summary>
    /// Reads the file and re-keys every entry from its stored account name. The keys written in the file
    /// are not trusted: a file written by another build (or edited by hand) could use different keys, and
    /// then <see cref="GetAccountNames"/> would list an account that <see cref="TryGetPassword"/> cannot find.
    /// </summary>
    private Dictionary<string, StoredCredential> Load()
    {
        var credentials = new Dictionary<string, StoredCredential>(StringComparer.Ordinal);
        if (!File.Exists(filePath))
        {
            return credentials;
        }

        var stored = JsonSerializer.Deserialize<Dictionary<string, StoredCredential>>(File.ReadAllText(filePath), PipeJson.IndentedOptions);
        var valid = (stored?.Values ?? Enumerable.Empty<StoredCredential>())
            .Where(c => !string.IsNullOrWhiteSpace(c.AccountName) && !string.IsNullOrEmpty(c.ProtectedPassword));
        foreach (var credential in valid)
        {
            credentials[KeyOf(credential.AccountName)] = credential;
        }

        return credentials;
    }

    private void Store(Dictionary<string, StoredCredential> credentials) =>
        AtomicFile.WriteAllText(filePath, JsonSerializer.Serialize(credentials, PipeJson.IndentedOptions));

    private sealed record StoredCredential(string AccountName, string ProtectedPassword);
}

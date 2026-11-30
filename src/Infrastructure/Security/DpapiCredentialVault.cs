using System.Security.Cryptography;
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

    private static string KeyOf(string accountName) => AccountName.Parse(accountName).ToKey();

    private static string Protect(string password) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), _entropy, DataProtectionScope.CurrentUser));

    private static string Unprotect(string protectedPassword) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedPassword), _entropy, DataProtectionScope.CurrentUser));

    private Dictionary<string, StoredCredential> Load()
    {
        if (!File.Exists(filePath))
        {
            return new Dictionary<string, StoredCredential>(StringComparer.Ordinal);
        }

        return JsonSerializer.Deserialize<Dictionary<string, StoredCredential>>(File.ReadAllText(filePath), PipeJson.IndentedOptions)
            ?? new Dictionary<string, StoredCredential>(StringComparer.Ordinal);
    }

    private void Store(Dictionary<string, StoredCredential> credentials) =>
        AtomicFile.WriteAllText(filePath, JsonSerializer.Serialize(credentials, PipeJson.IndentedOptions));

    private sealed record StoredCredential(string AccountName, string ProtectedPassword);
}

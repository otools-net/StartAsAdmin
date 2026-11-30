namespace Otools.Net.StartAsAdmin.Core.Parsing;

/// <summary>A Windows account split into domain and user, in the form <c>LogonUser</c> expects.</summary>
/// <param name="Domain">Domain or machine name; "." for the local machine; null for UPN names (user@domain).</param>
/// <param name="User">User name (or the full UPN).</param>
public sealed record AccountName(string? Domain, string User)
{
    private const string LocalMachine = ".";

    /// <summary>Parses <c>DOMAIN\user</c>, <c>.\user</c>, <c>user@domain</c> or a bare <c>user</c> (local account).</summary>
    public static AccountName Parse(string accountName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountName);
        var trimmed = accountName.Trim();

        var separator = trimmed.IndexOf('\\', StringComparison.Ordinal);
        if (separator > 0)
        {
            return new AccountName(trimmed[..separator], trimmed[(separator + 1)..]);
        }

        return trimmed.Contains('@', StringComparison.Ordinal)
            ? new AccountName(null, trimmed)
            : new AccountName(LocalMachine, trimmed);
    }

    /// <summary>Normalised key used to store credentials (case-insensitive, "." means this computer).</summary>
    public string ToKey() =>
        (Domain is null ? User : $"{NormalizeDomain(Domain)}\\{User}").ToUpperInvariant();

    public override string ToString() => Domain is null ? User : $"{Domain}\\{User}";

    /// <summary>
    /// Short form for people: just the user name for an account of this computer (<c>.\Admin</c> or
    /// <c>PC\Admin</c> → <c>Admin</c>, which <see cref="Parse"/> reads back as the same account); the full form
    /// for domain and UPN accounts.
    /// </summary>
    public string ToDisplay() => Domain is not null && NormalizeDomain(Domain) == LocalMachine ? User : ToString();

    /// <summary><see cref="ToDisplay"/> of a stored name; a blank name is returned unchanged.</summary>
    public static string Shorten(string accountName) =>
        string.IsNullOrWhiteSpace(accountName) ? accountName : Parse(accountName).ToDisplay();

    private static string NormalizeDomain(string domain) =>
        string.Equals(domain, Environment.MachineName, StringComparison.OrdinalIgnoreCase) ? LocalMachine : domain;
}

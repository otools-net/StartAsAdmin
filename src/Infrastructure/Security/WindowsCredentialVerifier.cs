using System.ComponentModel;
using Otools.Net.StartAsAdmin.Core.Abstractions;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Launching;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>Verifies credentials with LogonUser, so typos are caught before the next logon.</summary>
public sealed class WindowsCredentialVerifier : ICredentialVerifier
{
    public string? Verify(string accountName, string password)
    {
        try
        {
            using var token = TokenOperations.LogonAccount(AccountName.Parse(accountName), password);
            return TokenOperations.CanElevate(token)
                ? null
                : UiText.Format(InfrastructureStrings.Account_NotAdministrator, accountName);
        }
        catch (Win32Exception ex)
        {
            return ex.Message;
        }
        catch (ArgumentException ex)
        {
            return ex.Message;
        }
    }
}

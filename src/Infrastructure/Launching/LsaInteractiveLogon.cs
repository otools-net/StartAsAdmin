using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Otools.Net.StartAsAdmin.Core.Localization;
using Otools.Net.StartAsAdmin.Core.Parsing;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;
using Otools.Net.StartAsAdmin.Infrastructure.Resources;
using static Otools.Net.StartAsAdmin.Infrastructure.Interop.Win32Constants;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>
/// Interactive logon through <c>LsaLogonUser</c> that adds the logon SID of the user's session to the new token,
/// as Windows' own "Run as" (seclogon) does. Objects of the session that only its logon SID may open, such as the
/// theme section (<c>\Sessions\N\Windows\ThemeSection</c>), then work for the program: without it the program
/// cannot read the theme and draws itself in the classic Windows style. Requires SeTcbPrivilege (LocalSystem).
/// </summary>
internal static class LsaInteractiveLogon
{
    private const string LogonProcessName = "StartAsAdmin";
    private const string NegotiatePackage = "Negotiate";
    private const string TokenSourceName = "StAdmin";
    private const string LocalMachine = ".";

    /// <summary>Logs <paramref name="account"/> on and adds <paramref name="sessionLogonSid"/> to its token as a logon SID.</summary>
    public static SafeTokenHandle Logon(AccountName account, string password, SecurityIdentifier sessionLogonSid)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(sessionLogonSid);

        using var lsa = LsaConnection.Register();
        var package = lsa.LookupPackage(NegotiatePackage);
        using var logonInfo = KerbInteractiveLogonBuffer.Create(LogonDomain(account), account.User, password);
        using var origin = new AnsiLsaString(LogonProcessName);
        var sidBytes = new byte[sessionLogonSid.BinaryLength];
        sessionLogonSid.GetBinaryForm(sidBytes, 0);
        var sidBuffer = Marshal.AllocHGlobal(sidBytes.Length);
        try
        {
            Marshal.Copy(sidBytes, 0, sidBuffer, sidBytes.Length);
            var groups = new TOKEN_GROUPS_SINGLE
            {
                GroupCount = 1,
                Sid = sidBuffer,
                Attributes = SE_GROUP_MANDATORY | SE_GROUP_ENABLED_BY_DEFAULT | SE_GROUP_ENABLED | SE_GROUP_LOGON_ID,
            };
            var source = CreateTokenSource();
            var originString = origin.Value;

            var status = NativeMethods.LsaLogonUser(
                lsa.Handle, ref originString, SECURITY_LOGON_TYPE_INTERACTIVE, package, logonInfo.Pointer, logonInfo.Length,
                ref groups, ref source, out var profile, out _, out _, out var token, out _, out var subStatus);
            if (profile != IntPtr.Zero)
            {
                _ = NativeMethods.LsaFreeReturnBuffer(profile);
            }

            if (status != 0)
            {
                token.Dispose();
                var error = NativeMethods.LsaNtStatusToWinError(subStatus != 0 ? subStatus : status);
                throw new Win32Exception(error, UiText.Format(InfrastructureStrings.Launch_CredentialsRejected, account, new Win32Exception(error).Message));
            }

            return token;
        }
        finally
        {
            Marshal.FreeHGlobal(sidBuffer);
        }
    }

    /// <summary>The domain to send: "." becomes this computer's name, a UPN (no domain) an empty string.</summary>
    internal static string LogonDomain(AccountName account) => account.Domain switch
    {
        null => string.Empty,
        LocalMachine => Environment.MachineName,
        var domain => domain,
    };

    private static TOKEN_SOURCE CreateTokenSource()
    {
        if (!NativeMethods.AllocateLocallyUniqueId(out var luid))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not allocate a token source id.");
        }

        var name = new byte[sizeof(ulong)];
        Encoding.ASCII.GetBytes(TokenSourceName, name);
        return new TOKEN_SOURCE { SourceName = BitConverter.ToUInt64(name), SourceIdentifier = luid };
    }

    /// <summary>A trusted connection to the LSA (LsaRegisterLogonProcess; needs SeTcbPrivilege).</summary>
    private sealed class LsaConnection : IDisposable
    {
        private LsaConnection(IntPtr handle) => Handle = handle;

        public IntPtr Handle { get; }

        public static LsaConnection Register()
        {
            using var name = new AnsiLsaString(LogonProcessName);
            var value = name.Value;
            ThrowIfFailed(NativeMethods.LsaRegisterLogonProcess(ref value, out var handle, out _), "Could not connect to the LSA.");
            return new LsaConnection(handle);
        }

        public uint LookupPackage(string packageName)
        {
            using var name = new AnsiLsaString(packageName);
            var value = name.Value;
            ThrowIfFailed(NativeMethods.LsaLookupAuthenticationPackage(Handle, ref value, out var package), $"Could not find the {packageName} package.");
            return package;
        }

        public void Dispose() => _ = NativeMethods.LsaDeregisterLogonProcess(Handle);

        private static void ThrowIfFailed(int status, string message)
        {
            if (status != 0)
            {
                throw new Win32Exception(NativeMethods.LsaNtStatusToWinError(status), message);
            }
        }
    }

    /// <summary>An LSA_STRING over an unmanaged ANSI copy of the text.</summary>
    private sealed class AnsiLsaString : IDisposable
    {
        private readonly IntPtr buffer;

        public AnsiLsaString(string text)
        {
            buffer = Marshal.StringToHGlobalAnsi(text);
            var length = (ushort)Encoding.ASCII.GetByteCount(text);
            Value = new LSA_STRING { Length = length, MaximumLength = (ushort)(length + 1), Buffer = buffer };
        }

        public LSA_STRING Value { get; }

        public void Dispose() => Marshal.FreeHGlobal(buffer);
    }
}

/// <summary>
/// One unmanaged buffer holding a KERB_INTERACTIVE_LOGON followed by its three strings, as LsaLogonUser expects.
/// The buffer is zeroed before it is freed because it holds the password.
/// </summary>
internal sealed class KerbInteractiveLogonBuffer : IDisposable
{
    private KerbInteractiveLogonBuffer(IntPtr pointer, int length)
    {
        Pointer = pointer;
        Length = length;
    }

    public IntPtr Pointer { get; }

    public int Length { get; }

    public static KerbInteractiveLogonBuffer Create(string domain, string user, string password)
    {
        var headerSize = Marshal.SizeOf<KERB_INTERACTIVE_LOGON>();
        var length = headerSize + ((domain.Length + user.Length + password.Length) * sizeof(char));
        var pointer = Marshal.AllocHGlobal(length);
        var offset = headerSize;
        var header = new KERB_INTERACTIVE_LOGON
        {
            MessageType = Win32Constants.KerbInteractiveLogon,
            LogonDomainName = Append(pointer, ref offset, domain),
            UserName = Append(pointer, ref offset, user),
            Password = Append(pointer, ref offset, password),
        };
        Marshal.StructureToPtr(header, pointer, fDeleteOld: false);
        return new KerbInteractiveLogonBuffer(pointer, length);
    }

    /// <summary>Reads a string back from the buffer (tests).</summary>
    internal static string Read(UNICODE_STRING value) =>
        value.Length == 0 ? string.Empty : Marshal.PtrToStringUni(value.Buffer, value.Length / sizeof(char));

    internal KERB_INTERACTIVE_LOGON Header => Marshal.PtrToStructure<KERB_INTERACTIVE_LOGON>(Pointer);

    public void Dispose()
    {
        Marshal.Copy(new byte[Length], 0, Pointer, Length);
        Marshal.FreeHGlobal(Pointer);
    }

    private static UNICODE_STRING Append(IntPtr buffer, ref int offset, string text)
    {
        var bytes = text.Length * sizeof(char);
        var target = buffer + offset;
        Marshal.Copy(text.ToCharArray(), 0, target, text.Length);
        offset += bytes;
        return new UNICODE_STRING { Length = (ushort)bytes, MaximumLength = (ushort)bytes, Buffer = text.Length == 0 ? IntPtr.Zero : target };
    }
}

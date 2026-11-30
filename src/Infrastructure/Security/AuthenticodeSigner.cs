using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Security;

/// <summary>
/// Reads the Authenticode signer of a file, only when the embedded signature is valid and chains to a trusted
/// root. The certificate comes from WinVerifyTrust's own verification state for the open handle, so it belongs
/// to exactly the bytes that were verified. Revocation is not checked and nothing is downloaded (offline).
/// Catalog-signed Windows files have no embedded signature and return null; their hash pin still applies.
/// </summary>
internal static class AuthenticodeSigner
{
    /// <summary>The signer of the open <paramref name="file"/>, verified through that very handle, or null.</summary>
    public static SignerIdentity? TryGet(FileStream file)
    {
        ArgumentNullException.ThrowIfNull(file);
        var originalName = FileVersionInfo.GetVersionInfo(file.Name).OriginalFilename;
        if (string.IsNullOrWhiteSpace(originalName))
        {
            return null; // without a signed file name, any program of the same publisher would match
        }

        var subject = VerifiedSignerSubject(file);
        return subject is null ? null : new SignerIdentity(subject, originalName.Trim());
    }

    [SuppressMessage("Major Code Smell", "S3869:\"SafeHandle.DangerousGetHandle\" should not be called",
        Justification = "The caller keeps the FileStream open for the whole call; WinVerifyTrust only reads the raw handle, so it verifies exactly the file that is held locked.")]
    private static string? VerifiedSignerSubject(FileStream file)
    {
        var path = Marshal.StringToHGlobalUni(file.Name);
        var fileInfo = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
        var data = new WINTRUST_DATA();
        var action = WinTrust.GenericVerifyV2;
        try
        {
            Marshal.StructureToPtr(new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
                pcwszFilePath = path,
                hFile = file.SafeFileHandle.DangerousGetHandle(),
            }, fileInfo, fDeleteOld: false);
            data = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
                dwUIChoice = WinTrust.WTD_UI_NONE,
                fdwRevocationChecks = WinTrust.WTD_REVOKE_NONE,
                dwUnionChoice = WinTrust.WTD_CHOICE_FILE,
                pFile = fileInfo,
                dwStateAction = WinTrust.WTD_STATEACTION_VERIFY,
                dwProvFlags = WinTrust.WTD_REVOCATION_CHECK_NONE | WinTrust.WTD_CACHE_ONLY_URL_RETRIEVAL,
            };
            return WinTrust.WinVerifyTrust(WinTrust.NoUserInterface, ref action, ref data) == 0
                ? PrimarySignerSubject(data.hWVTStateData)
                : null;
        }
        finally
        {
            if (data.hWVTStateData != IntPtr.Zero)
            {
                data.dwStateAction = WinTrust.WTD_STATEACTION_CLOSE;
                WinTrust.WinVerifyTrust(WinTrust.NoUserInterface, ref action, ref data);
            }

            Marshal.FreeHGlobal(fileInfo);
            Marshal.FreeHGlobal(path);
        }
    }

    /// <summary>Leaf certificate of the primary signer (CRYPT_PROVIDER_SGNR.pasCertChain[0].pCert).</summary>
    private static string? PrimarySignerSubject(IntPtr stateData)
    {
        var providerData = WinTrust.WTHelperProvDataFromStateData(stateData);
        var signer = providerData == IntPtr.Zero ? IntPtr.Zero : WinTrust.WTHelperGetProvSignerFromChain(providerData, 0, false, 0);
        var chain = signer == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(signer, WinTrust.SignerCertChainOffset);
        var context = chain == IntPtr.Zero ? IntPtr.Zero : Marshal.ReadIntPtr(chain, WinTrust.ProviderCertContextOffset);
        if (context == IntPtr.Zero)
        {
            return null;
        }

        using var certificate = new X509Certificate2(context); // duplicates the context; ours is freed on CLOSE
        return certificate.Subject;
    }
}

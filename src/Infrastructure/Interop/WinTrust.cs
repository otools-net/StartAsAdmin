using System.Runtime.InteropServices;

namespace Otools.Net.StartAsAdmin.Infrastructure.Interop;

/// <summary>Authenticode verification (wintrust.dll). Layouts match WinTrust.h.</summary>
internal static partial class WinTrust
{
    /// <summary>WINTRUST_ACTION_GENERIC_VERIFY_V2: Authenticode policy (valid signature chaining to a trusted root).</summary>
    public static readonly Guid GenericVerifyV2 = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    public const uint WTD_UI_NONE = 2;
    public const uint WTD_REVOKE_NONE = 0;
    public const uint WTD_CHOICE_FILE = 1;
    public const uint WTD_STATEACTION_VERIFY = 1;
    public const uint WTD_STATEACTION_CLOSE = 2;
    public const uint WTD_REVOCATION_CHECK_NONE = 0x10;
    public const uint WTD_CACHE_ONLY_URL_RETRIEVAL = 0x1000;

    /// <summary>INVALID_HANDLE_VALUE as hwnd: no interactive user, never show UI.</summary>
    public static readonly IntPtr NoUserInterface = new(-1);

    /// <summary>Offset of <c>pasCertChain</c> in CRYPT_PROVIDER_SGNR: DWORD cbStruct, FILETIME sftVerifyAsOf, DWORD csCertChain.</summary>
    public const int SignerCertChainOffset = 16;

    /// <summary>Offset of <c>pCert</c> in CRYPT_PROVIDER_CERT (after DWORD cbStruct, pointer-aligned).</summary>
    public static readonly int ProviderCertContextOffset = IntPtr.Size;

    [LibraryImport("wintrust.dll")]
    internal static partial int WinVerifyTrust(IntPtr hwnd, ref Guid pgActionID, ref WINTRUST_DATA pWVTData);

    /// <summary>CRYPT_PROVIDER_DATA* of a verification kept open with WTD_STATEACTION_VERIFY.</summary>
    [LibraryImport("wintrust.dll")]
    internal static partial IntPtr WTHelperProvDataFromStateData(IntPtr hStateData);

    /// <summary>CRYPT_PROVIDER_SGNR* of the primary signer.</summary>
    [LibraryImport("wintrust.dll")]
    internal static partial IntPtr WTHelperGetProvSignerFromChain(
        IntPtr pProvData, uint idxSigner, [MarshalAs(UnmanagedType.Bool)] bool fCounterSigner, uint idxCounterSigner);
}

[StructLayout(LayoutKind.Sequential)]
internal struct WINTRUST_FILE_INFO
{
    public uint cbStruct;
    public IntPtr pcwszFilePath;
    public IntPtr hFile;
    public IntPtr pgKnownSubject;
}

[StructLayout(LayoutKind.Sequential)]
internal struct WINTRUST_DATA
{
    public uint cbStruct;
    public IntPtr pPolicyCallbackData;
    public IntPtr pSIPClientData;
    public uint dwUIChoice;
    public uint fdwRevocationChecks;
    public uint dwUnionChoice;
    public IntPtr pFile;
    public uint dwStateAction;
    public IntPtr hWVTStateData;
    public IntPtr pwszURLReference;
    public uint dwProvFlags;
    public uint dwUIContext;
    public IntPtr pSignatureSettings;
}

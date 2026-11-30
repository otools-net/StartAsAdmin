using System.ComponentModel;
using System.Runtime.InteropServices;
using Otools.Net.StartAsAdmin.Infrastructure.Interop;

namespace Otools.Net.StartAsAdmin.Infrastructure.Launching;

/// <summary>The environment variables of the account a token belongs to (PATH, TEMP, USERPROFILE...).</summary>
internal sealed class EnvironmentBlock : IDisposable
{
    private EnvironmentBlock(IntPtr pointer) => Pointer = pointer;

    public IntPtr Pointer { get; private set; }

    public static EnvironmentBlock Create(SafeTokenHandle token)
    {
        if (!NativeMethods.CreateEnvironmentBlock(out var pointer, token, false))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not build the environment of the target account.");
        }

        return new EnvironmentBlock(pointer);
    }

    public void Dispose()
    {
        if (Pointer != IntPtr.Zero)
        {
            NativeMethods.DestroyEnvironmentBlock(Pointer);
            Pointer = IntPtr.Zero;
        }
    }
}

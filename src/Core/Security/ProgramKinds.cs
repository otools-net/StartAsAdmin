namespace Otools.Net.StartAsAdmin.Core.Security;

/// <summary>
/// Programs that run whatever code their arguments name, and file types that are code. Started as an
/// administrator, a trusted script host with a user-writable script is as dangerous as a user-writable exe.
/// </summary>
public static class ProgramKinds
{
    private static readonly HashSet<string> _scriptHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "cmd.exe", "powershell.exe", "powershell_ise.exe", "pwsh.exe", "wscript.exe", "cscript.exe",
        "mshta.exe", "rundll32.exe", "regsvr32.exe", "msiexec.exe", "wmic.exe", "conhost.exe",
        "explorer.exe", "forfiles.exe", "msbuild.exe", "installutil.exe", "regasm.exe", "regsvcs.exe",
        "cmstp.exe", "hh.exe", "bash.exe", "wsl.exe", "python.exe", "pythonw.exe", "py.exe", "pyw.exe",
        "node.exe", "java.exe", "javaw.exe", "perl.exe", "ruby.exe", "regedit.exe", "reg.exe",
    };

    private static readonly HashSet<string> _codeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".scr", ".bat", ".cmd", ".ps1", ".psm1", ".psd1", ".vbs", ".vbe", ".js", ".jse",
        ".wsf", ".wsh", ".hta", ".sct", ".dll", ".ocx", ".cpl", ".msi", ".msp", ".lnk", ".inf", ".reg",
        ".py", ".pyw", ".jar", ".pl", ".rb",
    };

    /// <summary>True for interpreters and launchers such as cmd, PowerShell, rundll32 or mshta.</summary>
    public static bool IsScriptHost(string executablePath) =>
        !string.IsNullOrWhiteSpace(executablePath) && _scriptHosts.Contains(Path.GetFileName(executablePath));

    /// <summary>True when the file is a program, script, library or something Windows runs when opened.</summary>
    public static bool IsCodeFile(string path) =>
        !string.IsNullOrWhiteSpace(path) && _codeExtensions.Contains(Path.GetExtension(path));
}

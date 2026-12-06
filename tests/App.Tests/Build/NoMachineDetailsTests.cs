using System.Diagnostics;
using System.Text;

namespace Otools.Net.StartAsAdmin.App.Tests.Build;

/// <summary>
/// The repository is published, so committed files must not name the developer's PC or Windows account
/// (AGENTS.md rule 1). Machine-specific facts belong in the git-ignored <c>agents/local-environment.md</c>; docs and
/// tests use placeholders such as <c>MYPC\Admin</c> or <c>C:\Users\jane</c>. The names are read at run time, so the
/// test itself never contains them.
/// </summary>
public sealed class NoMachineDetailsTests
{
    // Names too generic to point at anyone; they appear on purpose as placeholders.
    private static readonly HashSet<string> GenericNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "user", "runner", "runneradmin", "localhost",
    };

    [Fact]
    public void TrackedFiles_DoNotContainThisPcOrUserName()
    {
        var names = new[] { Environment.MachineName, Environment.UserName }
            .Where(n => n.Length >= 4 && !GenericNames.Contains(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var root = RepositoryRoot();

        var hits = TrackedFiles(root)
            .Select(file => (file, text: ReadText(Path.Combine(root, file))))
            .Where(f => f.text is not null)
            .SelectMany(f => names
                .Where(name => f.text!.Contains(name, StringComparison.OrdinalIgnoreCase))
                .Select(name => $"{f.file} contains '{name}'"))
            .ToList();

        Assert.Empty(hits);
    }

    private static string[] TrackedFiles(string root)
    {
        var start = new ProcessStartInfo("git", "ls-files -z")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
        };
        using var git = Process.Start(start) ?? throw new InvalidOperationException("git could not be started.");
        var output = git.StandardOutput.ReadToEnd();
        git.WaitForExit();
        Assert.Equal(0, git.ExitCode);
        return output.Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>The file's text, or null for binary files (images, icons) and files deleted but not yet staged.</summary>
    private static string? ReadText(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(path);
        return Array.IndexOf(bytes, (byte)0) >= 0 ? null : Encoding.UTF8.GetString(bytes);
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Otools.Net.StartAsAdmin.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}

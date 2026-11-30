# Findings & gotchas (machine-independent)

Add an entry whenever something cost you time. Newest at the top. Machine-specific facts go to
`agents/local-environment.md` instead.

## Security / impersonation
- **Pipe-client impersonation leaked into later `Task.Run` work.** Calling `WindowsIdentity` /
  `WindowsPrincipal` APIs *inside* `NamedPipeServerStream.RunAsClient` left the client's token in .NET's
  async impersonation state; the next `Task.Run` (the launcher) then ran as the client, not SYSTEM. Symptom:
  "No password is stored" although the account was listed: the client could not read the SYSTEM-only vault,
  and `File.Exists` returns false on access denied. Fixes: `PipeClientIdentityResolver` only copies the
  token while impersonating, and `NamedPipeServer` runs every handler under
  `WindowsIdentity.RunImpersonatedAsync(SafeAccessTokenHandle.InvalidHandle, …)` (= process identity).
  Regression test: `NamedPipeIntegrationTests.Handler_NeverRunsUnderTheClientsImpersonationToken`.
- When a SYSTEM-only resource "is missing", check the thread identity first:
  `ICredentialVault.DescribeStorage()` reports it, and the launcher includes it in the error.

## Storage
- `DpapiCredentialVault.Load` re-keys entries from their stored `AccountName`, so keys in the file are never
  trusted (hardening; it was *not* the cause of the "No password is stored" bug above).

## WPF-UI
- **InfoBar ignores Content and Padding** (4.3): a button placed inside never renders. Banners with an
  action are plain `Border`s using the `InfoBar*Severity*Brush` resources (see `MainWindow.xaml`).
- **Pages must set `ScrollViewer.CanContentScroll="False"`.** Otherwise `NavigationViewContentPresenter`
  wraps the page in a `DynamicScrollViewer` (Page default is `True`), the page gets infinite height, its own
  ScrollViewer never scrolls, `*` rows stretch to the content and the mouse wheel appears dead.
- **Mouse wheel:** nested ScrollViewers swallow the wheel, and the MdXaml viewer did not scroll at all.
  `Views/Behaviors/MouseWheelScrollRouter` (registered in `App.OnStartup`) scrolls the innermost viewer
  under the mouse that can still move. Verified by sending real wheel input with `mouse_event`.

## Windows / Win32
- **Desktop ACL (0xC0000142):** a process created with another logon's token in the user's session
  fails to initialise unless that SID has access to `winsta0` and `winsta0\default`. A service in
  session 0 cannot open the window station of session N, so we run a helper verb
  (`grant-desktop-access`) as SYSTEM inside session N. See `architecture/service-launch.md`.
- **Linked token:** `TokenLinkedToken` returns a *primary* token only when the caller holds
  SeTcbPrivilege (LocalSystem). Otherwise it is an identification-level token and `CreateProcessAsUser` fails.
- **LoadUserProfile** needs SeBackupPrivilege and SeRestorePrivilege *enabled* in the service token
  (present but disabled by default) — we enable them at service start.
- **Elevated UI runs as the Admin account**: HKCU and `shell:startup` then point to the admin profile.
  Always resolve the interactive user's SID and use `HKU\<sid>`; the user's Startup folder comes from
  `User Shell Folders\Startup` with `%USERPROFILE%` replaced by `ProfileList\<sid>\ProfileImagePath`.
- **StartupApproved:** a missing value means enabled; byte 0 odd = disabled. RunOnce has no StartupApproved key.
- **Task Scheduler as another user = no UI.** Tasks for a different account run in a non-interactive
  session; tray apps like CoreTemp would be invisible. That is why Service mode is the default.

## WPF / WPF-UI
- **WPF projects don't import `System.IO` implicitly** (it would clash with `System.Windows.Shapes.Path`);
  the App csproj adds `<Using Include="System.IO" />`.
- **WPF-UI 4.x exports `Wpf.Ui.IThemeService`/`ThemeService`**: ours is `IAppThemeService` to avoid CS0104.
- **WPF-UI 4.3 API facts:** `NavigationView.SetPageProviderService(INavigationViewPageProvider)` (from the
  `Wpf.Ui.Abstractions` package), `ISnackbarService.SetSnackbarPresenter`, `MessageBox.ShowDialogAsync()`,
  `ApplicationThemeManager.Apply(theme, backdrop, updateAccent)`, `SystemThemeWatcher.Watch(window, backdrop, updateAccent)`.
  To inspect the API, use PowerShell 5.1 reflection on the **net481** DLL of the package (net8+ DLLs cannot
  be loaded by .NET Framework PowerShell).
- **Binding errors are silent.** Debug builds log them to `%LOCALAPPDATA%\Otools\StartAsAdmin\logs\binding-errors.log`;
  `build/smoke-test.ps1` renders everything and fails on any entry (verified by planting a broken binding).
- **BG1002 "…\obj\Debug\…\Views\Styles.baml cannot be found"** (target `MainResourcesGeneration`) appeared
  twice in a parallel solution build: once right after deleting `obj/`, once right after `build/publish.ps1`
  (which restores with `-r win-x64`). Building again always succeeded, and it could not be reproduced on demand
  (5 attempts, incl. clean + publish → build). A binlog of a good build shows only one App project instance,
  so it is not a duplicate build. Root cause unknown. If it shows up: build again; for CI, try
  `dotnet restore` followed by `dotnet build --no-restore`, or `-m:1` for the App project. Record new evidence here.
- **Pages load data in their `Loaded` handler**, not through WPF-UI's `INavigationAware`, to keep the behaviour
  explicit and testable.

## .NET / tooling
- **Renaming/moving project folders fails with "Access denied / resource busy"** while VS Code's C# Dev Kit
  and MSBuild worker nodes hold handles. `dotnet build-server shutdown` is not enough: stop the
  `MSBuild.dll /nodemode:1` dotnet processes and the Dev Kit processes (`csdevkit`, `Microsoft.CodeAnalysis.LanguageServer`,
  `Microsoft.VisualStudio.Code.Server/ServiceHost`) — **ask the user first**, it is their editor — then rename.
  VS Code restarts the language server; a "Reload Window" may be needed.
- **Pipe tests as a standard user:** the production pipe ACL grants instance creation only to
  SYSTEM/Administrators, so a test server running as a normal user fails on the *second* instance
  ("Access to the path is denied", surfacing when the server task is awaited). `NamedPipeServer` takes an
  optional `PipeSecurity`; tests add FullControl for the current user.
- **NSubstitute returns `""` (not null) for `string?` methods** that were not configured. Configure
  `.Returns((string?)null)` explicitly when null has meaning (e.g. "no error").
- **Namespace named `Registry`** (`Infrastructure.Registry`, `Tests.Registry`) hides `Microsoft.Win32.Registry`;
  use `RegistryKey.OpenBaseKey(...)` or alias `Win32Registry = Microsoft.Win32.Registry`.
- **`dotnet test` on .NET 10 + xunit.v3:** VSTest mode is rejected ("Testing with VSTest target is no
  longer supported"). `global.json` opts into `"test": { "runner": "Microsoft.Testing.Platform" }`; run
  `dotnet test --project <proj>` or `dotnet test --solution <slnx>`.
- **TFM:** use plain `net10.0-windows` *without* `SupportedOSPlatformVersion` (setting it to 10.x fails with
  NETSDK1135 because the platform version is 7.0). A versioned TFM (`net10.0-windows10.0.19041.0`) works but
  ships the ~25 MB WinRT projection `Microsoft.Windows.SDK.NET.dll`, which we do not need.
- **Referencing the Service exe from the App** for build order: `ReferenceOutputAssembly="false"` alone still
  copies the service apphost into the app folder; add `Private="false"`. The `CopyServiceBinaries` target
  copies the full service output into `service\`.
- **xunit.v3:** use `TestContext.Current.CancellationToken` for async calls (xUnit1051 analyzer).
- **LiveChartsCore.SkiaSharpView.WPF 2.2.0 dropped:** it pulls OpenTK 3.3.1 / SkiaSharp.Views.WPF built for
  .NET Framework → NU1701 warnings that break the zero-warning rule. Dashboard charts are plain WPF
  templates (bars bound to normalised widths) instead.
- Microsoft.Extensions.* 11.0 exist on NuGet but we target net10.0 → keep the 10.0.x line.
- WPF-UI 4.x: `NavigationView` resolves pages through `INavigationViewPageProvider`; we implement it on top of the DI container.

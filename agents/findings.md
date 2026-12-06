# Findings & gotchas (machine-independent)

Add an entry whenever something cost you time. Newest at the top. Machine-specific facts go to
`agents/local-environment.md` instead.

## Launching as another account (theme)
- **A program started with another account's token in the user's session draws in the classic (Windows 98) style.**
  The session's theme section `\Sessions\N\Windows\ThemeSection` grants read access only to the session user's
  logon SID (S-1-5-5-x-y), SYSTEM, DWM and app containers. A `LogonUser` token has its own logon SID, so uxtheme
  cannot map the section and turns visual styles off. Fix: log on with `LsaLogonUser` and pass the session's logon
  SID in `LocalGroups` (needs SeTcbPrivilege), as seclogon ("Run as") does. An ACE on the section instead would be
  lost whenever the themes service recreates it. The elevated linked token (`TokenLinkedToken`) keeps the added
  group: verified with Core Temp started as Admin, elevated, 2026-12-06.

## Hardening (.NET runtime / event log)
- **`[SuppressMessage]` does not silence obsoletion warnings** (SYSLIB0057 on `X509Certificate.CreateFromSignedFile`).
  To read an Authenticode signer without obsolete APIs: `WinVerifyTrust` with `WTD_STATEACTION_VERIFY` →
  `WTHelperProvDataFromStateData` → `WTHelperGetProvSignerFromChain` → `pasCertChain[0].pCert` →
  `new X509Certificate2(IntPtr)`, then `WTD_STATEACTION_CLOSE`. Offsets: `pasCertChain` at 16 in
  CRYPT_PROVIDER_SGNR, `pCert` at `IntPtr.Size` in CRYPT_PROVIDER_CERT.
- **Most System32 binaries (notepad, cmd) are catalog-signed**, not embedded-signed: `WinVerifyTrust` on the file
  alone fails for them. `C:\Program Files\dotnet\dotnet.exe` has an embedded signature and is a handy test file.
- **`AppHostDotNetSearch` only changes the *published* apphost** (`_UpdateAppHostForPublish`); a Debug build's exe
  still honours `DOTNET_ROOT`. Verify on the publish output: `COREHOST_TRACE=1 COREHOST_TRACEFILE=x.txt` with a
  fake `DOTNET_ROOT`, then look for "search location options: 8" and "Using global install location".
  The service's `grant-desktop-access not-a-sid` verb exits at once, which makes it a handy probe.
- **`AppHostDotNetSearch=Global` breaks self-contained builds**: the apphost never looks next to itself, loads the
  global hostfxr, which then wants `hostpolicy.dll` in `C:\Program Files\dotnet\` ("Failed to run as a self-contained
  app"). The service just times out (SCM 7009/7000; the real error is a ".NET Runtime" 1023 event in the Application
  log). Use `AppLocal` when `$(SelfContained)` is true (guarded by `RuntimeSearchTests`).
- **Switching between framework-dependent and self-contained publishes reuses a stale apphost** from `obj\`
  (`apphost_publish.exe` is not rebuilt when only the mode changes), giving the same broken service as above.
  `build/publish.ps1` deletes `obj\<Configuration>\**\apphost*.exe` before each publish.
- **DataGrid `Width="Auto"` text columns + translations**: Auto columns grow with the longest (Spanish/Russian)
  text and push the following columns out of view at the minimum window width; star columns cannot compensate
  below their MinWidth. Use proportional columns with wrapping (or stack related values in one cell) instead
  (`TranslatedLayoutTests`).
- **Local builds all share one version** (MinVer: same commit → same `0.1.0-alpha.0.N`, FileVersion `0.1.0.0`).
  Anything that compares versions (e.g. `ElevationTarget`) sees a rebuilt portable exe as equal to the installed
  copy. Equal used to elevate the installed copy, which "reinstalled" itself and could never be repaired.
- **`StartupHookSupport=false`** shows up as `System.StartupHookProvider.IsSupported: false` in `*.runtimeconfig.json`.
  CLR profiler variables cannot be disabled from inside the process; only detected (`RiskyEnvironment`).
- **The event log logger drops Information by default** (Microsoft.Extensions.Logging.EventLog minimum is Warning),
  so audit entries that must reach the Application log are logged as Warning.
- **`FileShare.Read` handle = lock against swap**: while open, the file cannot be written, deleted or renamed
  (tested in `FilePinningTests`), and `CreateProcess` still opens it. NTFS normally also refuses to rename a
  folder that contains an open file, but that part is not covered by a test.

## Agent tooling
- **Writing C# through a Bash heredoc can collapse `\\` to `\`** even with a quoted `<<'EOF'`: a verbatim
  `@"\\server\share"` arrived as `@"\server\share"` and the UNC tests failed for the wrong reason. Write files
  that contain double backslashes with the Write/Edit tools, and grep for `@"\[a-z.?]` after a heredoc.
- **Most repo files are CRLF.** `sed`/`perl` patterns ending in `$` or `\n` silently do not match them (no error,
  no change). Use the Edit tool for CRLF files, or match `\r?$`, and check the change with `grep` afterwards.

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

## Notifications
- **`UseWindowsForms` in a WPF project adds global usings** (`System.Windows.Forms`, `System.Drawing`) that clash with
  WPF types (`Point`, `Brush`, `DragEventArgs`, our `HelpNavigator`). The App csproj removes them
  (`<Using Remove="…" />`) and aliases `Forms = System.Windows.Forms` where `NotifyIcon` is used. It also triggers
  WFO0003 about the DPI settings in `app.manifest` (they are WPF's): suppressed in the csproj.
- **A notification-area icon added before Explorer created the taskbar is silently lost**, balloon included. At logon the
  service is faster than Explorer, so the notifier waits for `Shell_TrayWnd` (`ShellTray`). Removing the icon also
  removes its balloon/toast, so the process stays until `BalloonTipClosed` (≈ 6–7 s with default Windows settings).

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
- **Binding errors are silent.** Debug builds log them to `%LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\binding-errors.log`;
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
- **Uninstall leftovers to remember when adding features:** anything the app or service creates outside
  ProgramData (startup entries it turns off, Task Scheduler tasks, shortcuts, event-log source) must also be
  undone in `ServiceUninstaller` / `WindowsServiceInstaller.UninstallAsync`. Tasks remember the entry they
  replaced in `ManagedTask.ImportedFrom`; only entries that were *on* are remembered.
- **`sc delete` while a handle is open** (Services console, Event Viewer, Task Manager) only marks the service
  for deletion; `sc create` then fails with 1072 until the last handle closes. `ServiceControlCommands.DescribeFailure`
  turns that into a readable message.
- **The service's event-log source** is registered automatically on its first log entry
  (`Microsoft.Extensions.Logging.EventLog`); delete it with `EventLog.DeleteEventSource` on uninstall.
- **`dotnet publish --self-contained false` + `-p:PublishSingleFile=true`** produced a *self-contained* bundle
  (SelfContained=true in the log, 180 MB exe, WPF `*_cor3.dll` next to it). Use the flags
  `--self-contained` / `--no-self-contained` instead (done in `build/publish.ps1`).
- **Portable single file:** the installed copy must not be a single-file exe. A self-contained WPF single file
  extracts native DLLs to `%TEMP%\.net\...`, which a non-elevated process of the same user can pre-plant;
  the elevated app / SYSTEM service would load them. So the portable exe embeds the folder layout as a zip
  (`StartAsAdmin.Payload.zip`) and Install extracts it straight into Program Files (`ZipInstallPayload`).
- **Version numbers come from MinVer**, which sets `AssemblyVersion` to `MAJOR.0.0.0`. `AssemblyName.Version`
  is therefore useless for display or cache keys; use `Core.ProductVersion.Of(assembly)` (informational
  version without `+commit`). CI must check out with `fetch-depth: 0`, or MinVer sees no tags.
- **Screenshots without seeing the screen:** `RenderTargetBitmap` of a Mica `FluentWindow` has a transparent
  background (Mica is drawn by DWM), so `ScreenshotRunner` paints `ApplicationBackgroundBrush` under a
  `VisualBrush` of the window content. Theme changes reset the accent to the Windows one; set
  `ApplicationAccentColorManager.Apply(color, theme)` after `ApplicationThemeManager.Apply` for a fixed accent.
- **Task Scheduler launches have no ready time** (`LaunchRecord.ReadyTime` is null); dashboard bars fall back
  to start time minus logon time instead of showing 0.
- **Replacing an ACL does not change the owner, and the owner can always rewrite the ACL** (implicit
  READ_CONTROL + WRITE_DAC). Any user can create folders in `%ProgramData%` and owns them, so a folder a
  SYSTEM service "secures" by ACL alone may still be controlled by the user who pre-created it.
  `DataFolderGuard` sets the owner first (needs `SeTakeOwnershipPrivilege` enabled), then the ACL. With
  .NET, a fresh `FileSecurity`/`DirectorySecurity` persists only the sections you changed, so `SetOwner`
  alone writes only the owner — needed because WRITE_DAC is not granted until you are the owner.
- **`%TEMP%` on this kind of machine can grant other specific accounts full control** (inherited ACEs for
  another local user SID). Security tests that inspect inherited ACLs must work in a sandbox folder with a
  protected ACL, or they see "untrusted" entries that have nothing to do with the code under test.
- **Junctions need no privilege** (`mklink /J`), unlike symbolic links: a standard user can plant one, and
  tests can create one. `File.GetAttributes` reads the link itself; `Directory.Delete(path, false)` on a
  junction removes only the link.
- **WPF + strongly typed `.resx` (`StronglyTypedLanguage` on `EmbeddedResource`)**: XAML that uses
  `{x:Static res:Strings.Key}` fails with CS0234 because WPF's first markup pass compiles a temporary
  `*_wpftmp` project before resource generation runs, and that project does not see files in `obj\`. Fix in the App
  csproj: a target `BeforeTargets="MarkupCompilePass1" DependsOnTargets="PrepareResourceNames;ResGen"` plus
  `<Compile Include="$(IntermediateOutputPath)Strings.g.cs" />` only when `$(MSBuildProjectName)` ends with `_wpftmp`
  (the main project already gets the file from GenerateResource; adding it there too duplicates it).
- **UI culture set inside the async `Startup` handler does not stick**: `CultureInfo.CurrentUICulture` is an
  AsyncLocal, so a change inside an `async void OnStartup` stays in that handler's flow. Bindings, converters and
  commands that run later on the same UI thread saw the thread's original culture (an explicit `en-US`, so even
  `DefaultThreadCurrentUICulture` did not help) and showed English next to translated text. Set the culture in the
  `App` constructor, at the root of the UI thread, before `Run()` (see `agents/conventions/localization.md`).
- **xUnit v3 can pin the test culture** with `"culture": "en-US"` in `xunit.runner.json` (here shared from
  `tests/Directory.Build.props`), so tests that compare English messages pass on a Spanish or Russian Windows.
- **A process whose current folder is inside a folder blocks deleting that folder.** The Start menu shortcut starts
  StartAsAdmin with the install folder as working folder, and child processes inherit it. The deferred uninstall
  script (`InstallFolderRemover`) therefore runs from `%SystemRoot%\System32`. Observed 2026-11-30: after an
  uninstall from the Program Files copy the whole folder was left behind (cause not confirmed; the script logs
  nothing because it uses `-ErrorAction SilentlyContinue`).
- **Drag and drop over an `ItemsControl` needs a background.** Without one the gaps between item containers are
  not hit-testable, so `DragOver` stops firing between cards and the drop line flickers. `DragReorder` sets
  `Transparent` when no background is set. It also skips presses that start on a `ButtonBase` (WPF-UI's
  `ToggleSwitch` is one) or a text box, so the buttons on a card still click normally.
- **WPF-UI 4.3 `ui:Button` with `Appearance` Danger, Success, Caution or Info is a transparent box** with the
  gradient elevation border and no hover colour; only Primary, Secondary, Dark and Light are filled. The
  Snackbar's close button takes the snackbar's `Appearance`, so it looked odd: `MainWindow.xaml` restyles it in
  `SnackbarPresenter.Resources`. The appearance brushes come from *template* triggers, which win over style
  setters but lose to *style* triggers, so a custom-coloured button sets its brushes in a style trigger
  (see `ElevateButton` in `App.xaml`).
- **`EventWaitHandleAcl.TryOpenExisting` returns false when the name belongs to another kind of object** (a mutex,
  for example), while `EventWaitHandleAcl.Create` throws `WaitHandleCannotBeOpenedException`. `AppInstanceChannel`
  treats both as "no usable copy there", so a squatted name never keeps the app from opening.
- **`Window.Closing` is also raised during `Application.Shutdown()`** (cancelling it is ignored then). A window that
  hides in the notification area on close would still hide, show its icon and its hint for a moment before the app
  exits. So every planned exit goes through `AppLifetime.Shutdown()` (restart elevated, language restart, smoke test,
  screenshots), Windows sign-out marks it in `App.OnSessionEnding`, and `MainWindow.OnClosing` checks
  `AppLifetime.IsExiting` first. A new `Application.Current.Shutdown()` call must use `AppLifetime.Shutdown()` instead.

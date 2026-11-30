# ADR-005 — Hardening the elevated app, allowed-unsafe tasks and the audit trail

**Status:** accepted (2026-11-30)

Same threat as ADR-004: a program running as the standard user wants administrator rights. ADR-004
protects the task list on disk. This ADR covers the other ways to get a task of the attacker's choice started.

## 1. Tasks allowed from an unsafe location (`AllowUntrustedLocation`)
Allowing such a task used to switch the trust check off for good: the user could replace the program later.
- On `SaveTask` the **service** hashes (SHA-256) the program and the code files in its arguments (any existing
  file for a script host) into `ManagedTask.Pins`. Pins sent by the app are ignored.
- Before every launch `FilePinning.Verify` opens each pinned file with `FileShare.Read` (no write, no delete),
  hashes it through that handle and keeps it open until the process is created. While the handle is open the
  file cannot be written, replaced or renamed (tested); NTFS normally also blocks renaming its folder (not tested). A changed, missing or new (unpinned) script
  blocks the launch; an allowed task saved before pinning existed is blocked until it is saved again.
- Not done: Authenticode signer pinning (would survive program updates). After an update the admin saves the
  task again. Task Scheduler mode only gets the check at "run now"; Task Scheduler starts the process itself.

## 2. The elevated app
"Run as administrator" builds the elevated process's environment from the user's profile
(`HKCU\Environment`), which the user (and their malware) controls.
- `StartupHookSupport=false` in App and Service: `DOTNET_STARTUP_HOOKS` is ignored (runtimeconfig
  `System.StartupHookProvider.IsSupported: false`).
- `AppHostDotNetSearch=Global` in App and Service: the published apphost ignores `DOTNET_ROOT` and app-local
  runtimes (host trace shows "search location options: 8"). Applied at publish only (that is what gets installed).
- CLR profiler variables (`CORECLR_PROFILER*`, `COR_PROFILER*`) and `DOTNET_ADDITIONAL_DEPS` cannot be blocked
  from inside the process: the profiler loads before managed code. `RiskyEnvironment` detects them and the
  elevated main window shows an error banner. Residual risk, shared by every elevated .NET app.
- `ElevationTarget`: "Restart as administrator" starts the installed Program Files copy when the running exe
  is in a user-writable folder, unless the running copy is newer (running a new portable exe is how admins
  upgrade). Before installation the running exe is the only option.

## 3. Development data-folder override
`StartAsAdmin:DataDirectory` is honoured only when not running as a Windows service (console runs, tests).

## 4. Audit trail
- `SaveTask`/`DeleteTask` write Warning events (2001/2002) to the Application log with the caller and a
  `TaskChanges` description (program, arguments, account, … before → after). Warning because the event log
  provider drops Information by default.
- The service stamps `LastChangedBy`/`LastChangedAt`; the Managed tasks page shows "Changed by … · …".
- `CheckTask` (reads ACLs as SYSTEM for arbitrary paths) requires an elevated administrator.

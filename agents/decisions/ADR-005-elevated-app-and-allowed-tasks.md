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
- Signed files also pin the Authenticode signer: `WinVerifyTrust` (generic verify v2, no revocation check,
  cache-only URL retrieval, so no network) on the held handle; the leaf certificate subject comes from the
  verification state (`WTHelperGetProvSignerFromChain`), not from re-reading the file. A changed file is accepted
  when validly signed by the same subject **and** with the same signed original file name (version resource).
  Without the file name any program of the publisher — for Microsoft, `cmd.exe` — could be swapped in.
  Residual risk: an older, validly signed version of the same program (downgrade) also matches.
- Unsigned and catalog-signed files (most of System32) keep the hash-only pin; after an update of such a
  program the admin saves the task again.
- Task Scheduler mode only gets the check at "run now"; Task Scheduler starts the process itself.
- `X509Certificate.CreateFromSignedFile` would be simpler but is obsolete (SYSLIB0057), and `SuppressMessage`
  does not silence obsoletion warnings; reading the certificate from the WinVerifyTrust state avoids both.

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

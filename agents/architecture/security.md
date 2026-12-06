# Security model

The service runs as **LocalSystem** and can start any program as an administrator. Treat every input as hostile.

1. **Pipe authorization** — only *elevated administrators* may call mutating commands
   (`SaveTask`, `DeleteTask`, `SetCredential`, `TestRun`). Read commands are open to local users.
   Network clients are denied by the pipe ACL.
2. **Task trust** — a task whose executable (or its folder) is writable by a non-admin identity lets a
   standard user swap the exe and get admin rights. The same goes for a trusted interpreter given a
   user-writable script (`cmd /c C:\Users\x\a.bat`, `rundll32 x.dll,Entry`), a not-yet-existing script path in a
   user-writable folder, an explicit user-writable working folder (DLL search), UNC paths, and URLs for script
   hosts. `ExecutableTrustChecker.Check(ManagedTask)` reports all of this at review (pipe `CheckTask`,
   elevated only) and before every launch; the service refuses such tasks unless the admin explicitly set
   `AllowUntrustedLocation`. Script hosts, user-writable data files and per-user import sources only warn.
   An allowed task is **pinned**: the service stores SHA-256 hashes of the files it runs at save time and,
   before each launch, verifies them while holding the files open without write/delete sharing (ADR-005).
3. **Credentials** — encrypted with DPAPI (CurrentUser scope **as SYSTEM**, plus entropy) in
   `credentials.json`, folder ACL SYSTEM-only. Passwords are never sent back to the UI.
   They are verified with `LogonUser` before being stored.
4. **Install location** — the service binary must live in `%ProgramFiles%` (admin-only write),
   never in the user's profile or a build folder, otherwise the user could replace the SYSTEM binary.
5. **Data folder** — `%ProgramData%\Otools.net\StartAsAdmin` is re-ACLed to SYSTEM + Administrators on service start
   by `DataFolderGuard`, which also fixes **owners** (a user who pre-created the folder would otherwise keep
   control), removes links, locks the `Otools.net` parent against delete/rename, and quarantines a task list a
   standard user could have written. `secure\tasks.seal` holds the SHA-256 of `tasks.json`; a list that does
   not match is quarantined at start and refused at run time. See [ADR-004](../decisions/ADR-004-data-folder-integrity.md).
   The `StartAsAdmin:DataDirectory` override is ignored when running as a Windows service.
   Uninstall with "delete data" removes it from the elevated app, after the service is stopped:
   `RestrictedFolderDeleter` enables `SeTakeOwnershipPrivilege`, takes ownership of the SYSTEM-only
   `secure\` folder and grants Administrators before deleting — nothing an elevated admin does not already have.
   The deferred delete of the Program Files copy runs PowerShell by its full System32 path, never via PATH.
6. **Pipe squatting** — a standard user could create the pipe name before the service starts and
   receive the admin password the app sends. Defences: the service creates its first instance with
   `FirstPipeInstance` (fails and logs if the name is taken), and the app (`NamedPipeTransport`) refuses
   any pipe whose **owner** is not SYSTEM or Administrators (`PipeSecurityFactory.IsTrustedServerOwner`).
   Clients get `ReadPermissions` so they can read the owner, but never `CreateNewInstance`.
7. **No work under the client's token** — the service impersonates a pipe client only to copy its token
   (`PipeClientIdentityResolver`), and runs every request handler under the process identity
   (`WindowsIdentity.RunImpersonatedAsync(SafeAccessTokenHandle.InvalidHandle, …)` in `NamedPipeServer`).
   Otherwise async work started by a handler can inherit the caller's identity (see findings.md).
8. **Elevated app** — its environment comes from the user's profile. Startup hooks are disabled
   (`StartupHookSupport=false`), the published apphost finds the runtime only in the global
   install, or in its own folder when self-contained (`AppHostDotNetSearch`, never `DOTNET_ROOT`), CLR profiler variables are detected and shown as an error banner, and
   "Restart as administrator" elevates the Program Files copy rather than a user-writable one (ADR-005).
9. **Logon notifications** — the service starts the app as the signed-in user with that user's own token (never
   elevated, never SYSTEM), and only the copy next to its own folder in Program Files. Task names and error texts are
   passed as quoted arguments (`CommandLineQuoting`), shortened, and only displayed; the process gains nothing the
   user does not already have.
10. **One app copy per session** — `AppInstanceChannel` creates the event `Local\Otools.net.StartAsAdmin.App` with full
   access for its creator and only signal/wait for the signed-in user, so a standard copy can wake an administrator
   copy. The signal only shows the window; it carries no data and changes nothing. A standard user could create the
   name first to keep the administrator copy from opening: an administrator copy therefore gives way only when another
   process in the session is the StartAsAdmin app exe (version info), and otherwise opens without the signal.
11. **Audit** — every SaveTask/DeleteTask is logged (Warning, events 2001/2002) with the caller and what changed;
   tasks carry `LastChangedBy`/`LastChangedAt`, shown on the Managed tasks page.

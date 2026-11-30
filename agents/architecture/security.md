# Security model

The service runs as **LocalSystem** and can start any program as an administrator. Treat every input as hostile.

1. **Pipe authorization** — only *elevated administrators* may call mutating commands
   (`SaveTask`, `DeleteTask`, `SetCredential`, `TestRun`). Read commands are open to local users.
   Network clients are denied by the pipe ACL.
2. **Executable trust** — a task whose executable (or its folder) is writable by a non-admin identity
   lets a standard user swap the exe and get admin rights. `ExecutableTrustChecker` reports this; the
   service refuses to launch such tasks unless the admin explicitly set `AllowUntrustedLocation`.
3. **Credentials** — encrypted with DPAPI (CurrentUser scope **as SYSTEM**, plus entropy) in
   `credentials.json`, folder ACL SYSTEM-only. Passwords are never sent back to the UI.
   They are verified with `LogonUser` before being stored.
4. **Install location** — the service binary must live in `%ProgramFiles%` (admin-only write),
   never in the user's profile or a build folder, otherwise the user could replace the SYSTEM binary.
5. **Data folder** — `%ProgramData%\Otools\StartAsAdmin` is re-ACLed to SYSTEM + Administrators on service start
   by `DataFolderGuard`, which also fixes **owners** (a user who pre-created the folder would otherwise keep
   control), removes links, locks the `Otools` parent against delete/rename, and quarantines a task list a
   standard user could have written. See [ADR-004](../decisions/ADR-004-data-folder-integrity.md).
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

# How a managed task starts elevated without UAC (Service mode)

Code: `Infrastructure/Launching/InteractiveProcessLauncher.cs`, `Infrastructure/Interop/*`.

1. `SessionAwareServiceLifetime.OnSessionChange` receives `SessionLogon` (session id N).
   On service start, if uptime < 5 min, the active console session is treated as a fresh logon too
   (auto-logon can beat the service).
2. `LogonOrchestrator` takes enabled Service-mode tasks ordered by `Order`, waits each task's `Delay`
   (measured from logon), then calls the launcher.
3. Token acquisition by `RunAs`:
   - `SpecificAccount`: `LogonUser(LOGON32_LOGON_INTERACTIVE)` with the DPAPI-stored password.
     If elevated is requested and `TokenElevationType == Limited`, take `TokenLinkedToken`
     (a SYSTEM caller with SeTcbPrivilege gets a usable primary token back).
   - `CurrentUser`: `WTSQueryUserToken(N)`; elevated only possible if that user is an admin.
   - `LocalSystem`: duplicate the service's own token.
4. `DuplicateTokenEx(TokenPrimary)` → `SetTokenInformation(TokenSessionId = N)`.
5. Desktop access: a token from a different logon cannot open the user's `winsta0\default`
   (process dies with 0xC0000142). The service starts **itself** as SYSTEM in session N with the verb
   `grant-desktop-access <sid>`; that helper adds allow ACEs for the account SID to the window station
   and desktop of session N. (A session-0 service cannot open another session's window station.)
6. `LoadUserProfile` + `CreateEnvironmentBlock` for the target account, then
   `CreateProcessAsUser(..., lpDesktop = "winsta0\default", CREATE_UNICODE_ENVIRONMENT)`.
7. `WaitForInputIdle` (max 60 s) gives the "ready" timestamp for the dashboard.

No step calls `ShellExecute` or uses the `runas` verb → no UAC dialog.

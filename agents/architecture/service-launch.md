# How a managed task starts elevated without UAC (Service mode)

Code: `Infrastructure/Launching/InteractiveProcessLauncher.cs`, `Infrastructure/Interop/*`.

1. `SessionAwareServiceLifetime.OnSessionChange` receives `SessionLogon` (session id N).
   On service start, if uptime < 5 min, the active console session is treated as a fresh logon too
   (auto-logon can beat the service).
2. `LogonOrchestrator` takes enabled Service-mode tasks ordered by `Order`, waits each task's `Delay`
   (measured from logon), then calls the launcher.
3. Token acquisition by `RunAs`:
   - `SpecificAccount`: `LsaLogonUser` (interactive, Negotiate package; `LsaInteractiveLogon`) with the DPAPI-stored
     password, adding the **logon SID of session N's user** (`WTSQueryUserToken(N)` → `TokenLogonSid`) to the token
     as `LocalGroups`, as Windows' own "Run as" (seclogon) does. Session objects shared only with that logon SID,
     above all `\Sessions\N\Windows\ThemeSection`, then open for the program; without it the program cannot read
     the theme and draws in the classic Windows style. If that SID cannot be read, it falls back to
     `LogonUser(LOGON32_LOGON_INTERACTIVE)` and logs a warning.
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

## Logon notifications

A session-0 service cannot show anything on the user's desktop. `LogonOrchestrator` calls `ILogonNotifier`
(`SessionUserNotifier`) when a session's plan starts (`started <count>`), for every launch that failed
(`failed <name> <error>`, including tasks blocked by the safety check) and when the task list is unusable
(`task-list-unusable`). The notifier starts `<install>\StartAsAdmin.exe --notify …` (the app next to the `service\`
folder) with `WTSQueryUserToken(N)`, **not elevated**, and does not wait for it. Arguments are built by
`LogonNotification.ToArguments` + `CommandLineQuoting.Join` and parsed back by `LogonNotification.Parse`.

The app (`App.OnStartup` → `LogonNotificationMode`) opens no window: it reads the user's settings (`NotifyAtLogon`,
default on; failures are always shown), waits for the taskbar (`ShellTray`, max 2 min: at logon it may not exist yet,
and an icon added before it is lost), shows a WinForms `NotifyIcon` balloon (a toast on Windows 10/11) in the user's
language, and exits when the balloon closes (max 30 s; removing the icon removes the notification). Clicking it opens
the app. Notification failures are only logged; they never affect the launches.

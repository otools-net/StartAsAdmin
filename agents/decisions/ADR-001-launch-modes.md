# ADR-001 — Launch modes: Windows Service (default) + Task Scheduler (per task)

**Status:** accepted (2026-11-30)

## Context
The user signs in as a standard user. Apps such as CoreTemp need admin rights and show a tray icon.
Requirement: they must start **elevated, at logon, with no UAC dialog**.

## Decision
Each managed task picks a `LaunchMode`:

1. **Service (default)** — `Otools.Net.StartAsAdmin.Service` runs as LocalSystem. On `SessionLogon`
   it obtains a token (`LogonUser` for a stored account → elevated linked token, or the session user's
   token, or SYSTEM), sets the token's session id to the user's session and calls
   `CreateProcessAsUser` with desktop `winsta0\default`. The process is created already elevated,
   so `consent.exe` (UAC) is never involved, and its windows/tray icon appear on the user's desktop.
2. **Task Scheduler** — a task under `\Otools.net\StartAsAdmin\` with `RunLevel=Highest`, a logon trigger
   with delay, and stored credentials (`TaskLogonType.Password`). Also no UAC prompt, but a task
   running as a *different* user runs in a non-interactive session: **no UI**. Only for headless apps.

## Consequences
- The admin password must be stored (DPAPI as SYSTEM for Service mode; by Task Scheduler for TS mode).
- UAC appears only when *configuring* StartAsAdmin (installing the service, editing tasks), never at logon.
- Never use `ShellExecute`/`Verb=runas` to start managed tasks — that triggers UAC.

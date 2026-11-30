# StartAsAdmin — implementation plan & progress

Legend: `[x]` done · `[~]` in progress / partially done · `[ ]` pending · `[!]` blocked / needs the user

**Goal:** a startup manager that starts admin apps (e.g. CoreTemp) at logon of a *standard* user,
elevated, with **no UAC dialog**, plus management of existing startup entries and a timing dashboard.
Decisions: launch mode per task (Service default, Task Scheduler for headless) · WPF-UI · first-run
wizard installs the service · agent env file `agents/local-environment.md`.
Architecture: see [agents/architecture/overview.md](../agents/architecture/overview.md).

Testing rule: every functionality ships with tests (see AGENTS.md rule 8).
Current status (2026-11-30): **286 tests passing**, Release build **0 warnings**, UI smoke test passing.

## Phase 1 — Scaffold
- [x] Directory.Build.props, Directory.Packages.props (CPM), global.json, .editorconfig, .gitignore
- [x] AGENTS.md, CLAUDE.md, `agents/` tree (architecture, conventions, domain, decisions, findings)
- [x] `agents/local-environment.md` (git-ignored) + template
- [x] Solution (`.slnx`) and projects: Core, Infrastructure, Service, App + 4 test projects
- [x] README
- [!] First commit on `main` (only when the user asks)

## Phase 2 — Core + Infrastructure
- [x] Core models, abstractions, pipe contracts, command-line splitter, task validator, launch planner, task factory
- [x] Registry Run/RunOnce provider + StartupApproved (Task Manager-compatible)
- [x] Startup folder provider (+ .lnk resolution, per-SID folder resolution)
- [x] Scheduled task provider (logon/boot triggers, excluding `\Microsoft\`)
- [x] JSON task repository, SQLite launch history, DPAPI credential vault, catalog with backups
- [x] Executable trust checker
- [x] Tests

## Phase 3 — Service (core of the "no UAC" requirement)
- [x] Win32 interop (tokens, CreateProcessAsUser, profile, environment, window station ACL)
- [x] `grant-desktop-access` helper verb
- [x] Interactive process launcher (CurrentUser / SpecificAccount / LocalSystem, elevated)
- [x] Session-aware service lifetime + logon orchestrator with delays + early-logon catch-up
- [x] Task Scheduler mode registrar
- [x] Pipe server with elevated-admin authorization + anti-squatting owner check (integration-tested)
- [x] Boot performance reader (event 100)
- [x] Event Log source `OtoolsStartAsAdmin`
- [!] Manual verification on a real logon (needs the user — see checklist below). The launch path
      (LogonUser → linked token → session → desktop ACL → CreateProcessAsUser) only runs as SYSTEM and
      is therefore not covered by automated tests.

## Phase 4 — App shell
- [x] WPF-UI FluentWindow, NavigationView, Mica, light/dark/system theme, DI host
- [x] Elevation service ("Restart as administrator", `--interactive-user-sid`)
- [x] Pipe client (`NamedPipeTransport` + typed `StartAsAdminServiceClient`)
- [x] Startup entries page (list, search, filter, enable/disable, delete with backup, open location, move to StartAsAdmin)
- [x] Managed tasks page (list, enable, edit, delete, test run, order)
- [x] Settings page (theme, service install/start/stop/uninstall, accounts)
- [x] Help page (Markdown user guide via MdXaml; "?" buttons open the matching topic)
- [x] Error log (`%LOCALAPPDATA%\Otools\StartAsAdmin\logs\app-errors.log`)
- [ ] Tray icon (WPF-UI.Tray) — optional, not started
- [ ] "Startup impact" per existing entry (Task Manager computes it from ETW; needs research)

## Phase 5 — Wizards
- [x] Reusable WizardWindow + WizardViewModel/WizardStepViewModel (validation per step, Back/Next/Finish)
- [x] First-run wizard (welcome → how it works → elevation (resumes after restart) → install service → admin account → import entries → done)
- [x] Task wizard (program → account → launch mode → timing → review with safety check + test run)

## Phase 6 — Dashboard
- [x] KPI tiles, time-to-ready per app bars, boot duration history, recent launches table

## Phase 7 — Docs & polish
- [x] User guide (8 pages in `docs/user-guide/`, shipped as `Help\` next to the app)
- [x] Release build with zero warnings
- [x] `build/publish.ps1` (framework-dependent or `-SelfContained`), `build/smoke-test.ps1`, `build/diag.sh`
- [ ] Screenshots in README (after the user's visual check)
- [ ] Installer (MSI/Inno) — deferred by decision; the setup wizard installs the service
- [ ] CI pipeline (build + test + Release gate) once a remote exists

## Verification checklist (manual, by the user)
- [ ] Visual check of every page in light and dark theme (Help page Markdown colours in dark mode especially)
- [ ] First-run wizard: "Restart as administrator" resumes at step 3; service installs into Program Files and is running
- [ ] CoreTemp as Service-mode task (Admin, elevated, 10 s delay): after sign-out/in its tray icon appears, **no UAC dialog**, Task Manager → Details shows user = Admin, Elevated = Yes
- [ ] Headless test app in Task Scheduler mode runs elevated with no prompt
- [ ] "Test run" from the UI: no prompt
- [ ] Disabling a Run entry shows as disabled in Task Manager → Startup apps
- [ ] Dashboard shows launch timings and boot duration
- [ ] Non-elevated UI cannot change tasks (read-only banner; pipe rejects)
- [ ] Task with exe in a user-writable folder is flagged and refused unless explicitly allowed
- [ ] Changing the Admin password + updating it in Settings keeps tasks working

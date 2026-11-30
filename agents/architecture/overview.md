# Architecture overview

```
StartAsAdmin.App (WPF, asInvoker; "admin mode" = relaunched elevated)
   │  reads startup entries directly (registry / folders / Task Scheduler)
   │  named pipe "Otools.Net.StartAsAdmin" (JSON lines)
   ▼
StartAsAdmin.Service (LocalSystem, auto start)
   │  SessionLogon → LogonOrchestrator → waits each task's delay → ITaskLauncher
   │  CreateProcessAsUser in the user's session  (see service-launch.md)
   ▼
%ProgramData%\Otools.net\StartAsAdmin\   tasks.json · history.db · credentials.json (SYSTEM only)
```

## Projects
| Folder (project) | Responsibility |
|---|---|
| `src/Core` (`Otools.Net.StartAsAdmin.Core`) | Models (`StartupEntry`, `ManagedTask`, `LaunchRecord`, `BootRecord`), abstractions, pipe contracts, command-line parsing, validation |
| `src/Infrastructure` (`Otools.Net.StartAsAdmin.Infrastructure`) | Registry/folder/Task Scheduler providers, JSON + SQLite stores, DPAPI vault, trust checker, Win32 interop, boot event reader |
| `src/Service` (`Otools.Net.StartAsAdmin.Service`) | Generic Host Windows Service, session-aware lifetime, logon orchestration, pipe server, `grant-desktop-access` helper verb |
| `src/App` (`Otools.Net.StartAsAdmin.App`) | WPF-UI shell, pages (Dashboard, Startup entries, Managed tasks, Settings, Help), wizards |
| `tests/<Project>.Tests` | xUnit v3 tests for each project (Core, Infrastructure, Service, App) |

## Output layout
The App build copies the Service build output into `<app>\service\`. The first-run wizard copies the
whole app folder to `%ProgramFiles%\Otools.net\StartAsAdmin\` (a folder standard users cannot write to)
and registers the service from there.

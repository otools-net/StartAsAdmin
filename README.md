# StartAsAdmin

**Start your admin tools at logon — elevated, and without the UAC password prompt.**

You use Windows with a standard account and keep a separate Admin account. Some programs, such as
**Core Temp**, need administrator rights, so every logon greets you with a UAC prompt asking for the Admin
password. StartAsAdmin makes that prompt go away: a small Windows service starts those programs for you as
the Admin account, already elevated, on your desktop — tray icons included.

It also shows and manages **everything else that starts with Windows**, and a **dashboard** of how long
startup took.

---

## Features

| | |
|---|---|
| 🛡️ **No UAC prompt at logon** | Programs start elevated as your Admin account through the StartAsAdmin service. |
| ⏱️ **Delays and order** | Each program waits its own delay after logon, so your desktop is usable sooner. |
| 🧭 **Startup entries** | Run/RunOnce keys, Startup folders and logon tasks in one list. Switch them off (Task Manager-compatible), delete them (with backup), or move them to StartAsAdmin in one click. |
| 📊 **Dashboard** | Boot duration, time until every program was ready, per-program timings and failures. |
| 🪄 **Wizards** | A setup wizard and a task wizard guide every step and validate input as you go. |
| 🔒 **Safe by design** | Only elevated administrators can change tasks, passwords are encrypted for SYSTEM only, replaceable programs are blocked, and the app refuses to talk to a fake service. |
| 🎨 **Windows 11 look** | Fluent design (WPF-UI) with Mica, light and dark themes. |

## Quick start

1. Download or build StartAsAdmin (see [Build](#build)) and run **`StartAsAdmin.exe`**.
2. The **setup wizard** opens:
   1. **Restart as administrator** — Windows asks for the Admin password *once*, because you are configuring StartAsAdmin.
   2. **Install service** — copies StartAsAdmin to `C:\Program Files\Otools\StartAsAdmin` and starts the service.
   3. **Admin account** — e.g. `.\Admin` and its password (verified, stored encrypted).
   4. **Move existing programs** — tick the ones that prompt for the password at logon (e.g. Core Temp).
3. Sign out and back in. Your programs start — **no prompt**.

The full user guide is in [docs/user-guide](docs/user-guide/01-getting-started.md) and inside the app (**Help**).

## How it works

```
 Logon ─► StartAsAdmin service (LocalSystem)
            │  waits each task's delay
            │  LogonUser(Admin) → elevated linked token → session of the signed-in user
            ▼
          CreateProcessAsUser(winsta0\default)  ─►  Core Temp runs elevated on your desktop
```

The process is created **already elevated**, so Windows' consent prompt (`consent.exe`) is never involved.
Tasks can alternatively use **Task Scheduler** ("run with highest privileges"), which also avoids UAC but
cannot show a UI for another account — useful only for background tools.

Details: [agents/architecture/service-launch.md](agents/architecture/service-launch.md).

## Security

The service can start programs as an administrator, so it is locked down:

- **Only elevated administrators** may add, change or test tasks and store passwords (checked by
  impersonating the pipe client).
- **Passwords** are verified with Windows, encrypted with DPAPI as SYSTEM, kept in a SYSTEM-only folder and
  never sent back to the app.
- **Replaceable programs are blocked**: if a standard user could modify the program or its folder, the
  launch is refused unless an administrator explicitly allowed it.
- **The service binary lives in Program Files**, where standard users cannot write.
- **No fake services**: the app only talks to a pipe owned by SYSTEM/Administrators; the service creates its
  pipe with `FirstPipeInstance` and denies network clients.

More: [agents/architecture/security.md](agents/architecture/security.md).

## Requirements

- Windows 10 or 11 (x64)
- .NET 10 Desktop Runtime (not needed for a self-contained build)
- An administrator account and its password

## Build

```powershell
dotnet build Otools.Net.StartAsAdmin.slnx                 # Debug
dotnet build Otools.Net.StartAsAdmin.slnx -c Release      # zero-warning gate (warnings are errors)
dotnet test  --solution Otools.Net.StartAsAdmin.slnx      # unit + integration tests
./build/smoke-test.ps1                                    # renders every page/wizard step, reports binding errors
./build/publish.ps1 [-SelfContained]                      # artifacts/publish/StartAsAdmin
```

Requires the .NET 10 SDK. The solution uses central package management (`Directory.Packages.props`),
SonarAnalyzer.CSharp and the .NET analyzers with `TreatWarningsAsErrors` in Release.

## Project layout

| Path | Contents |
|---|---|
| `src/Core` | Models, abstractions, pipe protocol, validation, dashboard math |
| `src/Infrastructure` | Registry / Startup folder / Task Scheduler providers, storage, DPAPI vault, Win32 launch code, pipe client/server |
| `src/Service` | The Windows service (Generic Host) |
| `src/App` | WPF app (WPF-UI, MVVM), wizards, pages |
| `tests/<Project>.Tests` | xUnit v3 tests for every project |
| `docs/` | User guide and the implementation plan ([docs/PLAN.md](docs/PLAN.md)) |
| `agents/` | Knowledge base for AI agents — start at [AGENTS.md](AGENTS.md) |

## Troubleshooting

See [docs/user-guide/07-troubleshooting.md](docs/user-guide/07-troubleshooting.md). Service messages are in
*Event Viewer → Application* (source **OtoolsStartAsAdmin**).

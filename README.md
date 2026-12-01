<div align="center">

<img src="src/App/Assets/StartAsAdmin.svg" width="96" height="96" alt="StartAsAdmin logo">

# StartAsAdmin

### Your admin tools start with Windows. Elevated. No password prompt.

[![CI](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml/badge.svg)](https://github.com/otools-net/StartAsAdmin/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/otools-net/StartAsAdmin?include_prereleases&sort=semver&label=release)](https://github.com/otools-net/StartAsAdmin/releases)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows&logoColor=white)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Offline](https://img.shields.io/badge/telemetry-none-10893E)

**English** · [Español](README.es.md) · [Русский](README.ru.md)

[**Download**](https://github.com/otools-net/StartAsAdmin/releases/latest) ·
[User guide](docs/user-guide/01-getting-started.md) ·
[How it works](#how-it-works) ·
[Security](#security)

<br>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/managed-tasks-dark.png">
  <img src="docs/images/managed-tasks-light.png" width="860" alt="StartAsAdmin managed tasks: programs that start elevated as the Admin account at logon">
</picture>

</div>

---

## The problem

You do the sensible thing: everyday work in a **standard account**, and a separate **Admin account** for
changes. But some programs that you want running all the time need administrator rights, for example
hardware monitors, fan controllers, RGB and peripheral tools. So **every single logon** starts like this:

> 🛑 *User Account Control: Do you want to allow this app to make changes to your device?*
> *Enter the Admin password…* (once for each of those programs)

The usual workarounds all cost you something:

| Workaround | No prompt at logon | Window & tray icon visible | UAC stays on | Starts elevated |
|---|:---:|:---:|:---:|:---:|
| Run key / Startup folder | ❌ | ✅ | ✅ | ✅ after the prompt |
| Task Scheduler "highest privileges" as Admin | ✅ | ❌ runs hidden | ✅ | ✅ |
| Turn UAC off / work as admin | ✅ | ✅ | ❌ | ✅ |
| **StartAsAdmin** | ✅ | ✅ | ✅ | ✅ |

## The fix

StartAsAdmin installs a small Windows service once. At every logon it starts your chosen programs **as your
Admin account, already elevated, on your own desktop**. Windows and tray icons appear as usual. The UAC prompt
never shows up, because the program never has to ask for elevation. You keep UAC on and keep working
as a standard user.

Windows asks for the Admin password **only while you set StartAsAdmin up**, never again at logon.

## Features

<table>
<tr>
<td width="50%" valign="top">

### 🛡️ Managed tasks
Your programs start elevated at logon as your Admin account, with **no UAC prompt**. Each program has its own
delay, its place in the order (drag and drop the cards) and an enable/disable switch. A **Test run** button starts
the program right now, exactly as at logon.

</td>
<td width="50%" valign="top">

### 🧭 Every startup entry in one list
One list shows the Run and RunOnce registry keys, the Startup folders and the logon tasks, for you and for all
users. You can switch entries off the same way Task Manager does, delete them with an automatic backup, or **move
one to StartAsAdmin** in one click.

</td>
</tr>
<tr>
<td valign="top">

### 📊 Startup dashboard
The dashboard shows how long Windows took to boot and when every program was ready after logon. It also shows
the timings of each program and any failures, so you can see what really slows your logon down. At logon, a
notification tells you that StartAsAdmin is running, and you can turn this notification off. Another notification
tells you about any program that fails to start.

</td>
<td valign="top">

### 🪄 Guided by wizards
A setup wizard installs the service, stores the Admin password (verified with Windows, encrypted) and moves
over your existing programs that ask for the password. A task wizard checks every input as you go.

</td>
</tr>
<tr>
<td valign="top">

### 🔒 Safe by design
Only elevated administrators can change tasks. Only SYSTEM can read the passwords. Programs that a
standard user could replace are blocked. The app refuses to talk to a fake service.

</td>
<td valign="top">

### 🎨 At home on Windows 11
StartAsAdmin has a Fluent design with Mica, light and dark themes, and a built-in user guide. The app and the
user guide are in English, Spanish and Russian. You can download it as one portable file.
It works fully offline: no telemetry, no ads, no account.

</td>
</tr>
</table>

## Screenshots

<table>
<tr>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/dashboard-dark.png">
  <img src="docs/images/dashboard-light.png" alt="Dashboard with boot duration history and per-program ready times">
</picture>
<p align="center"><b>Dashboard</b>: boot time and when each program was ready</p>
</td>
<td width="50%">
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/startup-entries-dark.png">
  <img src="docs/images/startup-entries-light.png" alt="All startup entries from registry, startup folders and scheduled tasks">
</picture>
<p align="center"><b>Startup entries</b>: everything that starts with Windows</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/wizard-setup-6-dark.png">
  <img src="docs/images/wizard-setup-6-light.png" alt="Setup wizard: move existing startup programs to StartAsAdmin">
</picture>
<p align="center"><b>Setup wizard</b>: move prompting programs over</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/wizard-task-5-dark.png">
  <img src="docs/images/wizard-task-5-light.png" alt="Task wizard review step with test run option">
</picture>
<p align="center"><b>Task wizard</b>: review, save and test</p>
</td>
</tr>
<tr>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/wizard-setup-2-dark.png">
  <img src="docs/images/wizard-setup-2-light.png" alt="Setup wizard explaining how StartAsAdmin works">
</picture>
<p align="center"><b>How it works</b>, explained before anything is installed</p>
</td>
<td>
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/settings-dark.png">
  <img src="docs/images/settings-light.png" alt="Settings: theme, service, stored accounts and about">
</picture>
<p align="center"><b>Settings</b>: theme, language, service and stored accounts</p>
</td>
</tr>
</table>

## Get started

1. **[Download](https://github.com/otools-net/StartAsAdmin/releases/latest)** `StartAsAdmin-<version>-portable.exe`,
   which needs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0), or the
   `-portable-selfcontained.exe`, which needs no runtime. Then run it.
2. The **setup wizard** opens:
   1. **Restart as administrator**: Windows asks for the Admin password *once*, because you are configuring StartAsAdmin.
   2. **Install service**: copies StartAsAdmin to `C:\Program Files\Otools.net\StartAsAdmin` and starts the service.
   3. **Admin account**: type the account, for example `.\Admin`, and its password. StartAsAdmin verifies the
      password and stores it encrypted.
   4. **Move existing programs**: tick the programs that ask for the password at logon.
3. Sign out and back in. Your programs start, **with no prompt**.

The full user guide is in [docs/user-guide](docs/user-guide/01-getting-started.md) and inside the app (**Help**).

**Requirements:** Windows 10 or 11 (x64), an administrator account and its password, and the .NET 10 Desktop
Runtime unless you use the self-contained download.

## How it works

```
 Logon ─► StartAsAdmin service (LocalSystem)
            │  waits each task's delay
            │  LogonUser(Admin) → elevated linked token → session of the signed-in user
            ▼
          CreateProcessAsUser(winsta0\default)  ─►  your program runs elevated on your desktop
```

The process is created **already elevated**, so Windows' consent prompt (`consent.exe`) is never involved.
A task can also use **Task Scheduler** ("run with highest privileges") instead. Task Scheduler also avoids UAC,
but it cannot show a UI for another account, so it only suits background tools.

Details: [agents/architecture/service-launch.md](agents/architecture/service-launch.md).

## Security

The service can start programs as an administrator, so it is locked down:

- **Only elevated administrators** may add, change or test tasks and store passwords. The service checks this
  by impersonating the pipe client.
- **Passwords** are verified with Windows, encrypted with DPAPI as SYSTEM, kept in a SYSTEM-only folder and
  never sent back to the app.
- **Replaceable programs are blocked**: if a standard user could modify the program or its folder, the
  launch is refused unless an administrator explicitly allowed it.
- **The service binary lives in Program Files**, where standard users cannot write.
- **No fake services**: the app only talks to a pipe that SYSTEM or the Administrators group owns. The service
  creates its pipe with `FirstPipeInstance` and denies network clients.

More: [agents/architecture/security.md](agents/architecture/security.md).

## Releases and versions

StartAsAdmin uses [Semantic Versioning](https://semver.org/). Every [release](https://github.com/otools-net/StartAsAdmin/releases)
ships:

| File | For |
|---|---|
| `StartAsAdmin-<version>-portable.exe` | One file, needs the .NET 10 Desktop Runtime (~17 MB) |
| `StartAsAdmin-<version>-portable-selfcontained.exe` | One file, nothing else to install (~185 MB) |
| `StartAsAdmin-<version>-win-x64.zip` | The plain folder: app, `service\` and `Help\` |
| `SHA256SUMS.txt` | Checksums of all files |

To update, run the new version and choose **Settings → Install / update**.

<details>
<summary><b>Building from source</b></summary>

<br>

Building needs the .NET 10 SDK and git, because the version is computed from git tags.

```powershell
dotnet build Otools.Net.StartAsAdmin.slnx                 # Debug
dotnet build Otools.Net.StartAsAdmin.slnx -c Release      # zero-warning gate (warnings are errors)
dotnet test  --solution Otools.Net.StartAsAdmin.slnx      # unit + integration tests
./build/smoke-test.ps1                                    # renders every page/wizard step in en, es and ru, reports binding errors
./build/publish.ps1 [-SelfContained]                      # artifacts/publish/StartAsAdmin (folder)
./build/publish.ps1 -Portable [-SelfContained]            # artifacts/publish/StartAsAdmin-portable/StartAsAdmin.exe (one file)
./build/package-release.ps1                               # artifacts/release: the release files above
```

**Portable build**: a single `StartAsAdmin.exe` that runs from anywhere, for example a USB stick or Downloads.
It contains the normal folder layout as a zip. **Install service** extracts that layout into
`C:\Program Files\Otools.net\StartAsAdmin`, so the installed copy is an ordinary folder.

**Versions** come from git tags via [MinVer](https://github.com/adamralph/minver): the tag `v1.2.0` builds
`1.2.0`, and later commits build `1.2.1-alpha.0.N`. Pushing a `v*.*.*` tag runs the
[release workflow](.github/workflows/release.yml), which builds, tests and publishes the GitHub release.
Every push and pull request runs [CI](.github/workflows/ci.yml). Details:
[agents/conventions/versioning.md](agents/conventions/versioning.md).

The solution uses central package management (`Directory.Packages.props`), SonarAnalyzer.CSharp and the
.NET analyzers with `TreatWarningsAsErrors` in Release. The UI texts are in `.resx` files (English, Spanish
and Russian). See [agents/conventions/localization.md](agents/conventions/localization.md).

| Path | Contents |
|---|---|
| `src/Core` | Models, abstractions, pipe protocol, validation, dashboard math |
| `src/Infrastructure` | Registry / Startup folder / Task Scheduler providers, storage, DPAPI vault, Win32 launch code, pipe client/server |
| `src/Service` | The Windows service (Generic Host) |
| `src/App` | WPF app (WPF-UI, MVVM), wizards, pages |
| `tests/<Project>.Tests` | xUnit v3 tests for every project |
| `docs/` | User guide (`docs/user-guide`, `es/`, `ru/`), screenshots and the implementation plan ([docs/PLAN.md](docs/PLAN.md)) |
| `agents/` | Knowledge base for AI agents: start at [AGENTS.md](AGENTS.md) |

</details>

## Troubleshooting

See [docs/user-guide/07-troubleshooting.md](docs/user-guide/07-troubleshooting.md). Service messages are in
*Event Viewer → Application* (source **Otools.net.StartAsAdmin**).

## About

StartAsAdmin is part of **Otools.net**, a family of small tools that respect your privacy. It works
completely offline. It does not collect data, show ads or need an online account. Everything it stores stays
on your PC. Saved passwords are encrypted, and only the StartAsAdmin service can read them.

## License

StartAsAdmin is free software under the [MIT License](LICENSE).

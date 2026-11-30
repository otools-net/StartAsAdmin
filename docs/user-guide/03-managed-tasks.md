# Managed tasks

A **managed task** is a program StartAsAdmin starts for you at logon. Each task has:

| Setting | Meaning |
|---|---|
| Program | Full path of the program, plus optional arguments and working folder. |
| Account | Who it runs as: your Admin account (recommended), the signed-in user, or SYSTEM. |
| Run elevated | Starts it with administrator rights — **without a UAC prompt**. |
| Launch mode | *Service* (visible on your desktop) or *Task Scheduler* (background only). |
| Delay | Seconds to wait after logon before starting it. |
| Enabled | Disabled tasks are kept but not started. |

Editing needs **administrator mode** and a running service.

## Add a task (wizard)

Click **Add task**. The wizard has five steps:

1. **Program** — click **Browse…** and pick the program (e.g. `C:\Program Files\Hardware Monitor\Monitor.exe`).
   The name is filled in for you. Add arguments such as `/min` if the program supports them.
2. **Account** — keep **A specific account** and choose your Admin account. If its password is not stored
   yet, type it here; it is verified with Windows. Keep **Run elevated** ticked.
3. **Launch mode** — keep **StartAsAdmin service** for anything with a window or tray icon.
   Choose **Task Scheduler** only for background tools (see below).
4. **Timing** — the delay after logon. The default 0 starts the program right away; add a few seconds for programs you do not need immediately.
5. **Review** — check the summary. Leave **Start it now to test** ticked to try it immediately.
   Click **Save task**.

## Test run

**Test run** starts the task right now, in your session, exactly as it would start at logon. If no UAC
prompt appears and the program opens, logon will work too. The result appears at the bottom of the window
and in the Dashboard's *Recent launches*.

## Order and delays

Tasks start when their delay has passed, counted from logon. When two tasks have the same delay, the
order of the list decides which starts first. To change it, drag a task by its card (the **⋮⋮** grip on the
left) and drop it where the line appears, or use the arrows (**↑ / ↓**).

## Service mode vs Task Scheduler mode

| | Service (recommended) | Task Scheduler |
|---|---|---|
| UAC prompt | none | none |
| Windows and tray icons | **visible** | **not visible** when running as another account |
| Runs as the signed-in user | yes | no |
| Timing on the dashboard | start + ready time | start time only |

Task Scheduler runs programs for another account in a hidden session, so a tray app would
run but you would never see it. Use it only for tools without a user interface.

## Safety check: "a standard user can change what this task runs"

The service starts programs as an administrator. If a standard user could change what runs, anyone
could swap it for something else and get administrator rights. StartAsAdmin therefore **refuses** a task when
a standard user can change:

- the **program file** or its folder (for example because it lives in *Downloads* or *Desktop*);
- a **script or library named in the arguments**, such as `cmd.exe /c C:\Users\you\start.bat`,
  `powershell -File …\script.ps1` or `rundll32 …\plugin.dll,Start` — even when the program itself is a
  trusted Windows tool. This includes a script that does not exist yet in a folder a user can write to;
- an explicit **working folder** (Windows also looks there for DLLs);
- anything on a **network share** (`\\server\…`), or a web address given to a script host such as `mshta`.

The check runs when you review the task and again before **every** start, so a script that becomes
writable later is caught too.

Best fix: install the program and its scripts under `C:\Program Files`. If you really must, tick **"I understand
the risk — start it anyway"** in the Review step.

When you allow a task this way, StartAsAdmin remembers a fingerprint (SHA-256 hash) of the program and of any
script it runs. Before every start it checks the fingerprint and keeps the files locked while the program
starts, so nobody can swap them in the meantime.

If the program is **digitally signed**, StartAsAdmin also remembers the publisher. An update that is validly
signed by the same publisher, for the same program, is accepted without any action from you. For unsigned
programs an update fails the check with *changed since an administrator allowed it*: open the task in the
wizard and save it again to accept the new version.

The Review step also shows **notes** that do not block the task: the program is a script host (cmd,
PowerShell, rundll32…) that runs whatever its command says; a data file in the arguments (a log or settings
file) can be changed by a standard user; or the task came from a **per-user** startup entry, which any
program you run could have added. The first-run wizard shows the same notes next to each program it offers
to move. Only keep such tasks if you recognise the command.

## Edit, disable, delete

- **Edit** (pencil) reopens the wizard with the current settings.
- The **switch** on the left enables or disables a task without deleting it.
- **Delete** removes the task (and its Task Scheduler entry, if any).

Each task shows **Changed by** with the administrator account and time of the last save. Every save and
delete is also recorded in *Event Viewer → Windows Logs → Application*, source **Otools.net.StartAsAdmin**
(events 2001 and 2002), with what changed. A change you did not make is a reason to investigate.

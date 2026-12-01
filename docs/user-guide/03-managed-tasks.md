# Managed tasks

A **managed task** is a program that StartAsAdmin starts for you at logon. Each task has these settings:

| Setting | Meaning |
|---|---|
| Program | The full path of the program. You can also give arguments and a working folder. |
| Account | The account that the program runs as: your Admin account (recommended), the signed-in user, or SYSTEM. |
| Run elevated | Starts the program with administrator rights, **without a UAC prompt**. |
| Launch mode | *Service*, which shows the program on your desktop, or *Task Scheduler*, which runs it in the background only. |
| Delay | The number of seconds to wait after logon before the program starts. |
| Enabled | StartAsAdmin keeps a disabled task, but does not start it. |

To edit tasks, StartAsAdmin must be in **administrator mode**, and the service must be running.

## Add a task (wizard)

Click **Add task**. The wizard has five steps:

1. **Program** — click **Browse…** and pick the program, for example
   `C:\Program Files\Hardware Monitor\Monitor.exe`. StartAsAdmin fills in the name for you. Add arguments such as `/min` if the program supports them.
2. **Account** — keep **A specific account** and choose your Admin account. If the password of that account is
   not stored yet, type it here. StartAsAdmin verifies it with Windows. Keep **Run elevated** ticked.
3. **Launch mode** — keep **StartAsAdmin service** for anything with a window or tray icon.
   Choose **Task Scheduler** only for background tools (see below).
4. **Timing** — set the delay after logon. The default, 0, starts the program right away. Add a few seconds for
   programs that you do not need immediately.
5. **Review** — check the summary. Leave **Start it now to test** ticked to try it immediately.
   Click **Save task**.

## Test run

**Test run** starts the task right now, in your session, exactly as it would start at logon. If no UAC
prompt appears and the program opens, logon will work too. The result appears at the bottom of the window
and in *Recent launches* on the Dashboard.

## Order and delays

Tasks start when their delay has passed, counted from logon. When two tasks have the same delay, the
order of the list decides which task starts first. To change the order, drag a task by the **⋮⋮** grip on the left
of its card, and drop it where the line appears. You can also use the arrows (**↑ / ↓**).

## Service mode vs Task Scheduler mode

| | Service (recommended) | Task Scheduler |
|---|---|---|
| UAC prompt | none | none |
| Windows and tray icons | **visible** | **not visible** when running as another account |
| Runs as the signed-in user | yes | no |
| Timing on the dashboard | start + ready time | start time only |

When a program runs as another account, Task Scheduler runs it in a hidden session. A tray app would run, but
you would never see it. Use Task Scheduler only for tools that have no user interface.

## Safety check: "a standard user can change what this task runs"

The service starts programs as an administrator. If a standard user could change what runs, anyone
could replace the program with something else and get administrator rights. So StartAsAdmin **refuses** a task
when a standard user can change any of these:

- The **program file** or its folder, for example because the program is in *Downloads* or on the *Desktop*.
- A **script or library that is named in the arguments**, such as `cmd.exe /c C:\Users\you\start.bat`,
  `powershell -File …\script.ps1` or `rundll32 …\plugin.dll,Start`. This applies even when the program itself
  is a trusted Windows tool. It also applies to a script that does not exist yet, in a folder that a user can
  write to.
- A **working folder** that is set in the task. Windows also looks for DLLs in that folder.
- Anything on a **network share** (`\\server\…`), or a web address that is given to a script host such as
  `mshta`.

The check runs when you review the task and again before **every** start, so StartAsAdmin also catches a script
that becomes writable later.

The best fix is to install the program and its scripts under `C:\Program Files`. If you really must use another
place, tick **"I understand the risk — start it anyway"** in the Review step.

When you allow a task this way, StartAsAdmin remembers a fingerprint (SHA-256 hash) of the program and of any
script it runs. Before every start, StartAsAdmin checks the fingerprint. It also keeps the files locked while the
program starts, so nobody can replace them in the meantime.

If the program is **digitally signed**, StartAsAdmin also remembers the publisher. StartAsAdmin then accepts an
update of the same program that has a valid signature of the same publisher, and you don't have to do anything. If
the program is not signed, an update fails the check with the message *changed since an administrator allowed
it*. To accept the new version, open the task in the wizard and save it again.

The Review step also shows **notes**, which do not block the task. A note appears in these cases:

- The program is a script host (cmd, PowerShell, rundll32…), which runs whatever its command says.
- A standard user can change a data file in the arguments, such as a log or settings file.
- The task came from a **per-user** startup entry. Any program that you run could have added such an entry.

The setup wizard shows the same notes next to each program that it offers to move. Only keep such tasks if you
recognise the command.

## Edit, disable, delete

- **Edit** (pencil) reopens the wizard with the current settings.
- The **switch** on the left enables or disables a task without deleting it.
- **Delete** removes the task (and its Task Scheduler entry, if any).

Each task shows **Changed by**: the administrator account that last saved the task, and the time of that save.
StartAsAdmin also records every save and every delete, with what changed, in *Event Viewer → Windows Logs →
Application*. The source is **Otools.net.StartAsAdmin**, and the events are 2001 and 2002. If you find a change
that you did not make, investigate it.

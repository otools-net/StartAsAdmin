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
arrows (**↑ / ↓**) decide which starts first.

## Service mode vs Task Scheduler mode

| | Service (recommended) | Task Scheduler |
|---|---|---|
| UAC prompt | none | none |
| Windows and tray icons | **visible** | **not visible** when running as another account |
| Runs as the signed-in user | yes | no |
| Timing on the dashboard | start + ready time | start time only |

Task Scheduler runs programs for another account in a hidden session, so a tray app would
run but you would never see it. Use it only for tools without a user interface.

## Safety check: "a standard user could replace this program"

The service starts programs as an administrator. If a standard user could change the program file (for
example because it lives in *Downloads* or *Desktop*), anyone could swap it for something else and get
administrator rights. StartAsAdmin therefore **refuses** such programs.

Best fix: install the program under `C:\Program Files`. If you really must, tick **"I understand the risk —
start it anyway"** in the Review step.

## Edit, disable, delete

- **Edit** (pencil) reopens the wizard with the current settings.
- The **switch** on the left enables or disables a task without deleting it.
- **Delete** removes the task (and its Task Scheduler entry, if any).

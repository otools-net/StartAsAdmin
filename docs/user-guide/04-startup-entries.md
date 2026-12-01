# Startup entries

This page lists everything Windows starts at logon, from all the usual places:

| Source | Where Windows keeps it |
|---|---|
| Registry | `Run` and `RunOnce` keys, for your user and for all users (64-bit and 32-bit) |
| Startup folder | your Startup folder and the all-users Startup folder |
| Task Scheduler | tasks that run at logon or at boot (Windows' own tasks are hidden) |

## What you can do

- **Switch on/off** — enables or disables the entry **the same way Task Manager does**, so the change also
  shows in *Task Manager → Startup apps*. You can't disable a *RunOnce* entry, only delete it.
- **Move to StartAsAdmin** (shield icon) — opens the task wizard, already filled in with this program. The
  task is set to run as your Admin account, elevated, without UAC. When you save the task, StartAsAdmin switches
  the original entry off.
  Use this for programs that ask for the Admin password at logon.
- **Show in Explorer** (folder icon) — opens the shortcut's folder or the file's location.
- **Delete** — removes the entry. StartAsAdmin saves a backup to
  `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups`, so that you can restore the entry by hand. The backup is a
  small `.json` file, plus a copy of the shortcut.

Use **Search** and the **source filter** to find entries quickly.

## Which entries can I change?

- You can change the entries for **this user** in read-only mode too.
- To change the entries for **all users** and the **scheduled tasks**, you need administrator mode. Click
  **Restart as administrator** in the banner.

When StartAsAdmin runs as administrator, it still shows **your** entries, not the entries of the Admin account.
This is because StartAsAdmin remembers who you are when it restarts elevated.

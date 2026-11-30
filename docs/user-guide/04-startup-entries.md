# Startup entries

This page lists everything Windows starts at logon, from all the usual places:

| Source | Where Windows keeps it |
|---|---|
| Registry | `Run` and `RunOnce` keys, for your user and for all users (64-bit and 32-bit) |
| Startup folder | your Startup folder and the all-users Startup folder |
| Task Scheduler | tasks that run at logon or at boot (Windows' own tasks are hidden) |

## What you can do

- **Switch on/off** — enables or disables the entry **the same way Task Manager does**, so the change also
  shows in *Task Manager → Startup apps*. *RunOnce* entries cannot be disabled, only deleted.
- **Move to StartAsAdmin** (shield icon) — opens the task wizard pre-filled with this program, set to run as
  your Admin account, elevated, without UAC. After saving, the original entry is switched off.
  Use this for programs that ask for the Admin password at logon.
- **Show in Explorer** (folder icon) — opens the shortcut's folder or the file's location.
- **Delete** — removes the entry. A backup (a small `.json` file, plus a copy of the shortcut) is saved to
  `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups` so you can restore it by hand.

Use **Search** and the **source filter** to find entries quickly.

## Which entries can I change?

- Entries for **this user** can be changed in read-only mode too.
- Entries for **all users** and **scheduled tasks** need administrator mode. Click
  **Restart as administrator** in the banner.

When StartAsAdmin runs as administrator it still shows **your** entries (not the Admin account's): it
remembers who you are when it restarts elevated.

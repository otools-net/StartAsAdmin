# Troubleshooting

## "The StartAsAdmin service is not running"

Open **Settings → StartAsAdmin service**. If it says *Not installed*, run the setup wizard. If it says
*Stopped*, restart StartAsAdmin as administrator and click **Start**. You can also check
*services.msc → Otools.net StartAsAdmin*.

## A program did not start at logon

A notification *Could not start …* tells you right away, with the reason.

1. Open **Dashboard → Recent launches** and read the *Result* column.
2. Use **Test run** on the task: it starts the program exactly as at logon and shows any error.

| Message | What to do |
|---|---|
| *Windows rejected the credentials…* / *user name or password is incorrect* | The Admin password changed. Update it in **Settings → Accounts**. |
| *No password is stored for…* | Add the account in **Settings → Accounts**. |
| *Blocked for safety: a standard user could change what this task runs* | The rest of the message names the file or folder. Move the program, the script in its arguments, or the working folder under `C:\Program Files`, or allow it explicitly in the task wizard's Review step. |
| *Blocked for safety: '…' changed since an administrator allowed it* | The task was allowed from an unsafe location and its program or script changed. If you updated it yourself, open the task and save it again; otherwise treat it as an attack. |
| *Blocked for safety: … save it again to confirm the program* | The task was allowed from an unsafe location in an older version. Open it in the wizard and save it once. |
| *The task list was changed outside StartAsAdmin* | Restart the service (**Settings → Stop / Start**): it sets the list aside and the Dashboard explains what to do. |
| *…is not an administrator, so … cannot run elevated* | Choose your Admin account for this task instead of the signed-in user. |
| *Windows could not start…* | Check the program path; the program may have been moved or uninstalled. |

## The Dashboard says "Task list quarantined"

When the service starts it checks that only Windows and administrators can change its data folder
(`C:\ProgramData\Otools.net\StartAsAdmin`), and that the task list still matches the fingerprint the service
saved with it. If a standard user could have changed the list (for example because a program created that
folder before StartAsAdmin was installed), or someone edited the file by hand, the service moves the list
aside to `tasks.json.quarantined-<date>`, starts nothing from it and repairs the folder permissions.
Always change tasks through the app: editing or restoring `tasks.json` by hand also triggers this.

1. Open **Managed tasks** and re-create the tasks you want. Look at the quarantined file first (as
   administrator) if you want to see what it contained, and be suspicious of entries you do not recognise.
2. Delete the quarantined file as administrator to clear the warning.
3. Consider scanning the PC for malware: something may have tried to get administrator rights.

## Red banner: "Suspicious environment variables"

StartAsAdmin found variables such as `COR_PROFILER_PATH`, `CORECLR_PROFILER_PATH` or `DOTNET_STARTUP_HOOKS`.
When a program is started as administrator, Windows hands it the environment of your user profile, which any
program you run can change; these variables make .NET load extra code into it. Unless you set them yourself
(developers sometimes do, for profiling tools), remove them in *System Properties → Environment Variables*,
close StartAsAdmin, and scan the PC for malware before you change any task.

## The administrator prompt shows a different StartAsAdmin.exe

Once StartAsAdmin is installed, **Restart as administrator** starts the installed copy in
`C:\Program Files\Otools.net\StartAsAdmin` instead of a copy in Downloads or on the Desktop, because a copy there
could have been replaced by another program. A copy of the same or a newer version, such as one you just
downloaded, is still started itself, so it can upgrade or repair the installation.

## I still get a UAC prompt at logon

The original startup entry is probably still enabled. Open **Startup entries**, find the program and switch
it **off** (or delete it). Managed tasks themselves never cause a UAC prompt.

## The program runs but I don't see it

Check the task's launch mode. In **Task Scheduler** mode, programs running as another account are invisible.
Edit the task and choose **StartAsAdmin service**.

## Where are the logs?

| What | Where |
|---|---|
| Service messages | *Event Viewer → Windows Logs → Application*, source **Otools.net.StartAsAdmin** |
| App errors | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\app-errors.log` |
| Deleted startup entries (backups) | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups` |
| Task list and launch history (admin only) | `C:\ProgramData\Otools.net\StartAsAdmin` |

## Uninstall completely

1. **Settings → Uninstall** (administrator mode).
2. Keep **Turn the original startup entries back on** ticked and tick **Also delete the task list, launch
   history and saved passwords**.
3. Close StartAsAdmin. The only things left are your own app settings and the backups of deleted startup
   entries in `%LOCALAPPDATA%\Otools.net\StartAsAdmin`; delete that folder by hand if you do not need them.

**"Windows has not finished removing the previous service"** when installing right after an uninstall:
close the Services console, Event Viewer and Task Manager (they keep the old service open), then try
again, or restart Windows.

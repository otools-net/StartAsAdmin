# Troubleshooting

## "The StartAsAdmin service is not running"

Open **Settings → StartAsAdmin service**. If it says *Not installed*, run the setup wizard. If it says
*Stopped*, restart StartAsAdmin as administrator and click **Start**. You can also check
*services.msc → Otools.net StartAsAdmin*.

## A program did not start at logon

The notification *Could not start …* tells you right away, and it gives the reason.

1. Open **Dashboard → Recent launches** and read the *Result* column.
2. Use **Test run** on the task: it starts the program exactly as at logon and shows any error.

| Message | What to do |
|---|---|
| *Windows rejected the credentials…* / *user name or password is incorrect* | The Admin password changed. Update it in **Settings → Accounts**. |
| *No password is stored for…* | Add the account in **Settings → Accounts**. |
| *Blocked for safety: a standard user could change what this task runs* | The rest of the message names the file or folder. Move the program, the script in its arguments, or the working folder under `C:\Program Files`. You can also allow the task explicitly in the Review step of the task wizard. |
| *Blocked for safety: '…' changed since an administrator allowed it* | An administrator allowed the task from an unsafe location, and then its program or script changed. If you updated the program yourself, open the task and save it again. If you didn't, treat the change as an attack. |
| *Blocked for safety: … save it again to confirm the program* | An older version of StartAsAdmin allowed the task from an unsafe location. Open the task in the wizard and save it once. |
| *The task list was changed outside StartAsAdmin* | Restart the service with **Settings → Stop / Start**. The service sets the list aside, and the Dashboard explains what to do. |
| *…is not an administrator, so … cannot run elevated* | Choose your Admin account for this task instead of the signed-in user. |
| *Windows could not start…* | Check the program path. The program may have been moved or uninstalled. |

## The Dashboard says "Task list quarantined"

When the service starts, it checks that only Windows and administrators can change its data folder,
`C:\ProgramData\Otools.net\StartAsAdmin`. It also checks that the task list still matches the fingerprint that
the service saved with the list. The service sets the list aside if a standard user could have changed it, or if
someone edited the file by hand. A standard user can change the list, for example, when a program created that
folder before StartAsAdmin was installed. The service then moves the list to `tasks.json.quarantined-<date>`,
starts nothing from it, and repairs the folder permissions. Always change tasks through the app, because editing
or restoring `tasks.json` by hand also sets the list aside.

1. Open **Managed tasks** and re-create the tasks that you want. If you want to see what the quarantined file
   contained, look at it first as administrator. Be suspicious of entries that you do not recognise.
2. Delete the quarantined file as administrator to clear the warning.
3. Consider scanning the PC for malware, because something may have tried to get administrator rights.

## Red banner: "Suspicious environment variables"

StartAsAdmin found variables such as `COR_PROFILER_PATH`, `CORECLR_PROFILER_PATH` or `DOTNET_STARTUP_HOOKS`.
When a program is started as administrator, Windows gives it the environment of your user profile, and any
program that you run can change that environment. These variables make .NET load extra code into the program.
Developers sometimes set these variables for profiling tools. If you did not set them yourself, remove them in
*System Properties → Environment Variables*, close StartAsAdmin, and scan the PC for malware before you change any
task.

## The administrator prompt shows a different StartAsAdmin.exe

Once StartAsAdmin is installed, **Restart as administrator** starts the installed copy in
`C:\Program Files\Otools.net\StartAsAdmin`. It does not start a copy in Downloads or on the Desktop, because
another program could have replaced a copy there. But if the copy that you started has the same or a newer
version, for example a copy that you just downloaded, StartAsAdmin restarts that copy itself, so that it can
upgrade or repair the installation.

## I still get a UAC prompt at logon

The original startup entry is probably still enabled. Open **Startup entries**, find the program and switch
its entry **off**, or delete the entry. Managed tasks themselves never cause a UAC prompt.

## The program runs but I don't see it

Check the task's launch mode. In **Task Scheduler** mode, programs that run as another account are invisible.
Edit the task and choose **StartAsAdmin service**.

## Where are the logs?

| What | Where |
|---|---|
| Service messages | *Event Viewer → Windows Logs → Application*, source **Otools.net.StartAsAdmin** |
| App errors | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\app-errors.log` |
| Deleted startup entries (backups) | `%LOCALAPPDATA%\Otools.net\StartAsAdmin\Backups` |
| Task list and launch history (admin only) | `C:\ProgramData\Otools.net\StartAsAdmin` |

## Uninstall completely

1. In administrator mode, open **Settings** and click **Uninstall**.
2. Keep **Turn the original startup entries back on** ticked and tick **Also delete the task list, launch
   history and saved passwords**.
3. Close StartAsAdmin. The only things left are your own app settings and the backups of deleted startup
   entries in `%LOCALAPPDATA%\Otools.net\StartAsAdmin`. If you do not need them, delete that folder by hand.

If you see **"Windows has not finished removing the previous service"** when you install right after an uninstall,
close the Services console, Event Viewer and Task Manager, because they keep the old service open. Then try again,
or restart Windows.

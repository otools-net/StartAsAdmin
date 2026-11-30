# Troubleshooting

## "The StartAsAdmin service is not running"

Open **Settings → StartAsAdmin service**. If it says *Not installed*, run the setup wizard. If it says
*Stopped*, restart StartAsAdmin as administrator and click **Start**. You can also check
*services.msc → Otools StartAsAdmin*.

## A program did not start at logon

1. Open **Dashboard → Recent launches** and read the *Result* column.
2. Use **Test run** on the task: it starts the program exactly as at logon and shows any error.

| Message | What to do |
|---|---|
| *Windows rejected the credentials…* / *user name or password is incorrect* | The Admin password changed. Update it in **Settings → Accounts**. |
| *No password is stored for…* | Add the account in **Settings → Accounts**. |
| *Blocked for safety: a standard user could replace this program* | Install the program under `C:\Program Files`, or allow it explicitly in the task wizard's Review step. |
| *…is not an administrator, so … cannot run elevated* | Choose your Admin account for this task instead of the signed-in user. |
| *Windows could not start…* | Check the program path; the program may have been moved or uninstalled. |

## I still get a UAC prompt at logon

The original startup entry is probably still enabled. Open **Startup entries**, find the program and switch
it **off** (or delete it). Managed tasks themselves never cause a UAC prompt.

## The program runs but I don't see it

Check the task's launch mode. In **Task Scheduler** mode, programs running as another account are invisible.
Edit the task and choose **StartAsAdmin service**.

## Where are the logs?

| What | Where |
|---|---|
| Service messages | *Event Viewer → Windows Logs → Application*, source **OtoolsStartAsAdmin** |
| App errors | `%LOCALAPPDATA%\Otools\StartAsAdmin\logs\app-errors.log` |
| Deleted startup entries (backups) | `%LOCALAPPDATA%\Otools\StartAsAdmin\Backups` |
| Task list and launch history (admin only) | `C:\ProgramData\Otools\StartAsAdmin` |

## Uninstall completely

1. **Settings → Uninstall** (administrator mode).
2. Delete `C:\Program Files\Otools\StartAsAdmin` and `C:\ProgramData\Otools\StartAsAdmin`.
3. Delete the Start menu shortcut *StartAsAdmin* if it is still there.
4. Turn your programs' original startup entries back on if you want the old behaviour.

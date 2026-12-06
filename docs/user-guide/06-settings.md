# Settings

## Theme

Choose **Same as Windows** to follow the Windows theme, or choose **Light** or **Dark** to always use that
theme.

## Language

StartAsAdmin and this guide are available in **English**, **Español** and **Русский**. **Same as Windows** uses
the Windows display language, or English if StartAsAdmin is not translated into it. After you pick a language,
StartAsAdmin offers to restart, because the new language is used from the next start. Messages from the service,
for example the reason why a task was blocked, use the language of the app.

## Notification at logon

When the service starts your programs at logon, Windows shows the notification **StartAsAdmin is running**. The
notification says how many programs the service starts, so you know that StartAsAdmin is working. Turn
**Notification at logon** off if you do not want it. If a program **fails to start**, you always get a
notification, whatever this setting says. That notification says *Could not start …* and gives the reason. Click a
notification to open StartAsAdmin. Each Windows account has its own value of this setting.

## Notification area

StartAsAdmin can wait in the notification area, next to the clock, instead of in the taskbar:

- **Minimize to the notification area**: when you minimize the window, it disappears from the taskbar, and the
  StartAsAdmin icon appears in the notification area.
- **Close to the notification area**: when you close the window, StartAsAdmin keeps running in the notification
  area. The first time that this happens, a notification tells you so.

Click the icon to open the window again. To quit StartAsAdmin, right-click the icon and choose **Exit**. Both
settings are on when you start using StartAsAdmin. Turn them off if you want the window buttons to minimize and close
the window as usual. If you start StartAsAdmin again while it is running, the open window comes to the front instead
of a second window opening. Your programs start at logon whether StartAsAdmin is open or not, because the service starts
them. Each Windows account has its own values of these settings.

## StartAsAdmin service

This section shows whether the service is installed and running. In administrator mode, you can use these
buttons:

- **Install / update** — copies the current version to `C:\Program Files\Otools.net\StartAsAdmin` and
  registers the service, or registers it again. Use this after you download a new version.
- **Start / Stop** — starts or stops the service. While the service is stopped, your tasks do **not** start at
  logon.
- **Uninstall** — removes the service, its Task Scheduler tasks, the Start menu shortcut and the program
  folder in Program Files. If you uninstall from the copy in that folder, the folder is deleted when you close
  StartAsAdmin. The dialog offers two choices:
  - **Turn the original startup entries back on** (ticked by default) — the programs that you moved into
    StartAsAdmin start with Windows again, as before, with their usual password prompt. StartAsAdmin leaves alone
    the entries that you turned back on yourself, and the entries that no longer exist.
  - **Also delete the task list, launch history and saved passwords** (not ticked by default) — leave this box
    unticked to keep everything for a reinstall.
- **Run setup wizard** — runs the guided setup again.

## Accounts

This section lists the accounts whose passwords the service has stored. The passwords are:

- verified with Windows before they are saved, so a typo is reported immediately;
- encrypted so that only the service (SYSTEM) can read them;
- never shown again.

Click **Add account** to store the password of another account. For an account of this PC, the user
name is enough, for example `Admin`. For a domain account, type `DOMAIN\user` or `user@domain`. Accounts of this PC are listed
by their name only.

**If you changed the Admin password**, click the key button next to the account, enter the new password and
click **Verify and save**. All tasks, including Task Scheduler tasks, use the new password from the next logon.

If you remove an account, the tasks that use it fail until you add the account again.

## About

This section shows the version that you are running and a short description of StartAsAdmin. The title bar of
the window shows the version too. StartAsAdmin is
part of Otools.net. StartAsAdmin never goes online.

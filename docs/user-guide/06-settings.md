# Settings

## Theme

Follow Windows (**Same as Windows**), or always use **Light** or **Dark**.

## Language

StartAsAdmin and this guide are available in **English**, **Español** and **Русский**. **Same as Windows** uses
the Windows display language, or English if StartAsAdmin is not translated into it. After you pick a language,
StartAsAdmin offers to restart, because the new language is used from the next start. Messages from the service
(for example why a task was blocked) follow the language of the app.

## Notification at logon

When the service starts your programs at logon, Windows shows a notification **StartAsAdmin is running** with the
number of programs it starts, so you know StartAsAdmin is working. Turn **Notification at logon** off if you do not
want it. A program that **fails to start** is always notified (*Could not start …* with the reason), whatever this
setting says. Click a notification to open StartAsAdmin. The setting belongs to your Windows account.

## StartAsAdmin service

Shows whether the service is installed and running. In administrator mode you can:

- **Install / update** — copies the current version to `C:\Program Files\Otools.net\StartAsAdmin` and
  (re)registers the service. Use this after downloading a new version.
- **Start / Stop** — stopped means your tasks will **not** start at logon.
- **Uninstall** — removes the service, its Task Scheduler tasks, the Start menu shortcut and the program
  folder in Program Files (if you uninstall from that copy, the folder is deleted when you close StartAsAdmin).
  The dialog offers two choices:
  - **Turn the original startup entries back on** (ticked) — programs you moved into StartAsAdmin start with
    Windows again as before (with their usual password prompt). Entries you turned back on yourself, or that
    no longer exist, are left alone.
  - **Also delete the task list, launch history and saved passwords** (not ticked) — leave it unticked to
    keep everything for a reinstall.
- **Run setup wizard** — the guided setup again.

## Accounts

Accounts whose password the service has stored. Passwords are:

- verified with Windows before they are saved (a typo is reported immediately);
- encrypted so that only the service (SYSTEM) can read them;
- never shown again.

Click **Add account** to store the password of another account. For an account of this PC the user name
is enough (`Admin`); a domain account needs `DOMAIN\user` or `user@domain`. Accounts of this PC are listed
by their name only.

**Changed the Admin password?** Click the key button next to the account, enter the new password and click
**Verify and save**.
Tasks — including Task Scheduler tasks — use the new password from the next logon.

Removing an account makes tasks that use it fail until the account is added again.

## About

Shows the version you are running and a short description of StartAsAdmin. StartAsAdmin is part of
Otools.net. It never goes online.

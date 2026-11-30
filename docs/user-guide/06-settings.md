# Settings

## Theme

Follow Windows (**System**), or always use **Light** or **Dark**.

## StartAsAdmin service

Shows whether the service is installed and running. In administrator mode you can:

- **Install / update** — copies the current version to `C:\Program Files\Otools\StartAsAdmin` and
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

**Changed the Admin password?** Enter the account and the new password here and click **Verify and save**.
Tasks — including Task Scheduler tasks — use the new password from the next logon.

Removing an account makes tasks that use it fail until the account is added again.

## About

Shows the version you are running, a short description of StartAsAdmin and links to the other
Otools.net apps. The links open in your default browser. StartAsAdmin itself never goes online.

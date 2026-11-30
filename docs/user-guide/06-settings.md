# Settings

## Theme

Follow Windows (**System**), or always use **Light** or **Dark**.

## StartAsAdmin service

Shows whether the service is installed and running. In administrator mode you can:

- **Install / update** — copies the current version to `C:\Program Files\Otools\StartAsAdmin` and
  (re)registers the service. Use this after downloading a new version.
- **Start / Stop** — stopped means your tasks will **not** start at logon.
- **Uninstall** — removes the service. Your task list and accounts are kept, so reinstalling restores everything.
- **Run setup wizard** — the guided setup again.

## Accounts

Accounts whose password the service has stored. Passwords are:

- verified with Windows before they are saved (a typo is reported immediately);
- encrypted so that only the service (SYSTEM) can read them;
- never shown again.

**Changed the Admin password?** Enter the account and the new password here and click **Verify and save**.
Tasks — including Task Scheduler tasks — use the new password from the next logon.

Removing an account makes tasks that use it fail until the account is added again.

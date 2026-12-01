# Getting started

StartAsAdmin starts your administrator tools when you sign in — **elevated and without the UAC password prompt**.

## The problem it solves

Many people work with two Windows accounts:

- a **standard account** for everyday use, and
- an **Admin account** for changes that need administrator rights.

Some programs (for example hardware monitors, fan controllers or RGB tools) need administrator rights.
If they start with Windows, the standard account gets a **UAC prompt asking for the Admin password at every logon**.

StartAsAdmin removes that prompt. You install a small background service once. This service starts those
programs for you as the Admin account, already elevated, on your desktop. Their windows and tray icons appear as
usual.

## What you need

- Windows 10 or 11
- The .NET 10 Desktop Runtime. You don't need it if you use the self-contained download, which includes the
  runtime.
- The password of your Admin account. StartAsAdmin asks for it once, during setup.

StartAsAdmin comes as a single file, `StartAsAdmin.exe`, that you can run from anywhere. Nothing is
installed until you click **Install service** in the setup wizard.

## Five-minute setup

1. Start **StartAsAdmin**. The **setup wizard** opens automatically the first time.
2. Click **Restart as administrator** and enter the Admin password in the Windows prompt. This is the only
   time that Windows asks for it, because you are configuring StartAsAdmin, not starting your programs.
3. Click **Install service**. StartAsAdmin copies itself to `C:\Program Files\Otools.net\StartAsAdmin` and
   starts the service.
4. Enter your **Admin account** (for example `Admin`) and its password. Windows checks the password before
   StartAsAdmin stores it.
5. Tick the programs that currently ask for the Admin password at logon. These programs move into StartAsAdmin,
   and StartAsAdmin turns off their old startup entries.
6. Finish. When you sign out and back in, your programs start, and **no UAC prompt appears**.

## The main pages

| Page | What it is for |
|---|---|
| **Dashboard** | Shows how long Windows and each managed program took to start. |
| **Managed tasks** | Lists the programs that StartAsAdmin starts for you. You can add, edit, test and reorder them. |
| **Startup entries** | Lists everything else that Windows starts at logon. You can turn entries off, delete them, or move them to StartAsAdmin. |
| **Settings** | Sets the theme and the language (English, Español, Русский), and manages the background service and the stored accounts. |
| **Help** | Shows this guide. |

## Read-only mode and administrator mode

StartAsAdmin opens **read-only** when you start it from your standard account: you can look at everything.
To change something, click **Restart as administrator** in the blue banner. Windows asks for the Admin
password once, and the app reopens in administrator mode, where you can make changes.

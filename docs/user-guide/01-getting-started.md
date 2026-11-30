# Getting started

StartAsAdmin starts your administrator tools when you sign in — **elevated and without the UAC password prompt**.

## The problem it solves

Many people work with two Windows accounts:

- a **standard account** for everyday use, and
- an **Admin account** for changes that need administrator rights.

Some programs (for example hardware monitors, fan controllers or RGB tools) need administrator rights.
If they start with Windows, the standard account gets a **UAC prompt asking for the Admin password at every logon**.

StartAsAdmin removes that prompt. A small background service, installed once, starts those programs for you
as the Admin account, already elevated, on your desktop. Their windows and tray icons appear as usual.

## What you need

- Windows 10 or 11
- The .NET 10 Desktop Runtime, unless you use the self-contained download (it includes it)
- The password of your Admin account (asked once, while setting up)

StartAsAdmin comes as a single file, `StartAsAdmin.exe`, that you can run from anywhere. Nothing is
installed until you click **Install service** in the setup wizard.

## Five-minute setup

1. Start **StartAsAdmin**. The **setup wizard** opens automatically the first time.
2. Click **Restart as administrator** and enter the Admin password in the Windows prompt. This is the only
   time Windows asks — you are configuring StartAsAdmin, not starting your programs.
3. Click **Install service**. StartAsAdmin is copied to `C:\Program Files\Otools.net\StartAsAdmin` and the
   service starts.
4. Enter your **Admin account** (for example `Admin`) and its password. Windows checks it before it is stored.
5. Tick the programs that currently ask for the Admin password at logon. They move into
   StartAsAdmin and their old startup entry is turned off.
6. Finish. Sign out and back in: your programs start, and **no UAC prompt appears**.

## The main pages

| Page | What it is for |
|---|---|
| **Dashboard** | How long Windows and each managed program took to start. |
| **Managed tasks** | The programs StartAsAdmin starts for you. Add, edit, test, reorder. |
| **Startup entries** | Everything else Windows starts at logon. Turn entries off, delete them, or move them to StartAsAdmin. |
| **Settings** | Theme, language (English, Español, Русский), the background service, stored accounts. |
| **Help** | This guide. |

## Read-only mode and administrator mode

StartAsAdmin opens **read-only** when you start it from your standard account: you can look at everything.
To change something, click **Restart as administrator** in the blue banner. Windows asks for the Admin
password once and the app reopens with editing enabled.

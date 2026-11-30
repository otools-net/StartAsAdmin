# Setup wizard, step by step

The setup wizard opens the first time you start StartAsAdmin. You can run it again from **Settings → Run setup wizard**.
Use **Back** to return to a previous step; **Cancel** leaves everything as it is.

## Step 1 — Welcome

Explains what StartAsAdmin does and lets you choose the **Language** (English, Español, Русский, or the same as
Windows). Choosing one restarts StartAsAdmin in that language, back on this step. You can change it later in
**Settings → Language**. Click **Next**.

## Step 2 — How it works

A short summary of what happens at each logon and what you will be asked:

- the service runs in the background as SYSTEM, from Program Files;
- it keeps the Admin password encrypted, readable only by SYSTEM;
- at logon it waits each program's delay and starts it as the Admin account, elevated, on your desktop;
- Windows asks for the Admin password only while you configure StartAsAdmin — never at logon.

## Step 3 — Administrator rights

Installing a service needs administrator rights.

- If the step shows **"StartAsAdmin is running as administrator"**, click **Next**.
- Otherwise click **Restart as administrator**. Windows shows a UAC prompt: choose or type your Admin
  account and its password. StartAsAdmin closes and reopens **at this same step**.

If you cancel the prompt, nothing changes; click the button again when ready.

## Step 4 — Install the service

Click **Install service**. StartAsAdmin then:

1. copies itself to `C:\Program Files\Otools.net\StartAsAdmin` (only administrators can change files there,
   which protects the service from being replaced);
2. registers the **Otools.net StartAsAdmin** service to start automatically, and to restart if it ever fails;
3. adds a **StartAsAdmin** shortcut to the Start menu;
4. starts the service.

When the step says **"The service is installed and running"**, click **Next**.
From now on, open StartAsAdmin from the Start menu shortcut.

## Step 5 — Admin account

Enter the account your tools should run as:

| You type | Meaning |
|---|---|
| `Admin` | the local account *Admin* on this PC |
| `.\Admin` or `MYPC\Admin` | the same, written out in full |
| `CONTOSO\jane` | a domain account |

Enter its password and click **Next**. StartAsAdmin asks Windows to verify it; a typo is reported right
away. The password is stored encrypted and is never shown again. If a password is already stored for that
account, you can leave the field empty.

## Step 6 — Move existing programs (optional)

The list shows programs that already start with Windows. Tick the ones that ask for the Admin password at
logon. For each ticked program StartAsAdmin:

- creates a managed task running as your Admin account, elevated, through the service;
- spaces them out (0 s, 5 s, 10 s… after logon) so they do not all start at once;
- turns the original startup entry **off** (it is not deleted, you can turn it back on).

Tick nothing to skip this step.

## Step 7 — Done

Sign out and back in. Your programs appear without a UAC prompt. Check **Dashboard** to see how long each
one took to start.

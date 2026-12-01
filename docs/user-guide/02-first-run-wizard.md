# Setup wizard, step by step

The setup wizard opens the first time you start StartAsAdmin. You can run it again from **Settings → Run setup wizard**.
Use **Back** to return to a previous step. **Cancel** leaves everything as it is.

## Step 1 — Welcome

This step explains what StartAsAdmin does and lets you choose the **Language**: English, Español, Русский, or the
same as Windows. When you choose a language, StartAsAdmin restarts in that language and shows this step again. You
can change the language later in **Settings → Language**. Click **Next**.

## Step 2 — How it works

This step summarises what happens at each logon and what you will be asked:

- The service runs in the background as SYSTEM, from Program Files.
- The service keeps the Admin password encrypted, and only SYSTEM can read it.
- At logon, the service waits for the delay of each program, then starts the program as the Admin account,
  elevated, on your desktop.
- Windows asks for the Admin password only while you configure StartAsAdmin, never at logon.

## Step 3 — Administrator rights

Installing a service needs administrator rights.

- If the step shows **"StartAsAdmin is running as administrator"**, click **Next**.
- Otherwise click **Restart as administrator**. Windows shows a UAC prompt: choose or type your Admin
  account and its password. StartAsAdmin closes and reopens **at this same step**.

If you cancel the prompt, nothing changes. Click the button again when you are ready.

## Step 4 — Install the service

Click **Install service**. StartAsAdmin then does these four things:

1. It copies itself to `C:\Program Files\Otools.net\StartAsAdmin`. Only administrators can change the files
   there, and this protects the service from being replaced.
2. It registers the **Otools.net StartAsAdmin** service. The service starts automatically, and Windows restarts
   it if it ever fails.
3. It adds a **StartAsAdmin** shortcut to the Start menu.
4. It starts the service.

When the step says **"The service is installed and running"**, click **Next**.
From now on, open StartAsAdmin from the Start menu shortcut.

## Step 5 — Admin account

Enter the account that your tools should run as:

| You type | Meaning |
|---|---|
| `Admin` | the local account *Admin* on this PC |
| `.\Admin` or `MYPC\Admin` | the same, written out in full |
| `CONTOSO\jane` | a domain account |

Enter the password of the account and click **Next**. StartAsAdmin asks Windows to verify the password, so you
find out about a typo right away. StartAsAdmin stores the password encrypted and never shows it again. If a password
is already stored for that account, you can leave the field empty.

## Step 6 — Move existing programs (optional)

The list shows programs that already start with Windows. Tick the ones that ask for the Admin password at
logon. For each program that you tick, StartAsAdmin does these things:

- It creates a managed task that runs the program as your Admin account, elevated, through the service.
- It spaces the programs out (0 s, 5 s, 10 s… after logon), so that they do not all start at once.
- It turns the original startup entry **off**. The entry is not deleted, so you can turn it back on.

To skip this step, don't tick anything.

## Step 7 — Done

Sign out and back in. Your programs appear without a UAC prompt. Open the **Dashboard** to see how long
each program took to start.

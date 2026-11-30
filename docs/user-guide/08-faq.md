# FAQ

**Is it safe to store the Admin password?**
It is stored encrypted with Windows DPAPI under the SYSTEM account, in a folder only SYSTEM can read. Only
the StartAsAdmin service can decrypt it, and the app never displays it. Anyone who is already an
administrator on the PC could, in theory, extract it — but they already have admin rights.

**Can a standard user abuse StartAsAdmin to become administrator?**
That is what the safety rules prevent:
only an elevated administrator can add or change tasks; programs that a standard user could replace are
blocked; the service itself lives in Program Files where standard users cannot write; and the app refuses
to talk to a fake service.

**Why does the app ask for the Admin password when I configure it?**
Changing what runs as administrator must itself require administrator rights. That prompt appears only
while you configure StartAsAdmin — never when your programs start.

**Does it work with Windows "fast startup"?**
Yes. Tasks start at every **logon**, whatever kind of boot preceded it.

**Does it work when several people use the PC?**
Tasks start at every interactive logon on the console. Each person who signs in gets the enabled tasks
started on their own desktop.

**Does disabling an entry here affect Task Manager?**
Yes. Both use the same Windows setting, so the change shows up in Task Manager's *Startup apps* and vice versa.

**What happens if I uninstall a program that is a managed task?**
The launch fails with "Windows could not start…" and shows up as a failure on the dashboard. Delete or edit
the task.

# Before and after, by kind of text

These pairs come from StartAsAdmin's own texts (the rewrite of 2026-12-01). Each one names the habit that it shows
(`SKILL.md` explains the habits). They are illustrations: the right rewrite of another text depends on what that
text says, so do not reuse their sentence shapes as templates. Notice in each pair that the facts, the conditions
and the names are the same before and after.

## Descriptions under controls and wizard steps (`Strings.resx`)

| Before | After | Habit |
|---|---|---|
| For programs that do not need admin rights. | Use this for programs that do not need admin rights. | No verb |
| Highest rights, no user profile. Only for tools that are designed for it. | The program gets the highest rights, but no user profile. Use this only for tools that are designed to run as SYSTEM. | No verb; "it" has no noun |
| 0 starts it right after logon. Increase it if logon feels slow. | A delay of 0 starts the program right after logon. Increase the delay if logon feels slow. | The number and both pronouns lack their nouns |
| Windows shows one UAC prompt — enter the Admin account's password there. | Windows shows one UAC prompt. Enter the password of the Admin account in that prompt. | A dash joins a fact and an instruction; a stacked possessive |
| A user of this computer: just the name (Admin). A domain account: DOMAIN\user or user@domain. | For a user of this computer, type only the name, for example Admin. For a domain account, type DOMAIN\user or user@domain. | Colons in place of sentences |
| It will run as an administrator without a prompt. | This command will run as an administrator without a prompt. | "It" has no noun: the text is read alone |

A description that already reads well stays as it is: "Both modes start the program elevated without a UAC prompt.
Pick Service for programs with a window or tray icon." says what the step is about in two clear sentences.

## Messages, errors and refusals (`*Strings.resx`)

| Before | After | Habit |
|---|---|---|
| '{0}' will no longer start with Windows. A backup is saved so it can be restored by hand. | '{0}' will no longer start with Windows. StartAsAdmin saves a backup, so you can restore the entry by hand. | Nobody acts; "it" could be the backup or the entry |
| The password was verified and stored encrypted by the service. | The service verified the password and stored it encrypted. | The thing acts in place of the service |
| No password is stored for '{0}' (looked up as {1}). {2} Add it in Settings → Accounts. | No password is stored for '{0}', which StartAsAdmin looked up as {1}. {2} Add the account in Settings → Accounts. | A clause shortened to brackets; "it" far from its noun |
| Refusing to talk to the pipe: it was created by {0}, not by the StartAsAdmin service. | StartAsAdmin refuses to talk to the pipe, because {0} created it, not the StartAsAdmin service. | No subject; a colon in place of "because" |
| A program that fails to start is always notified. | You are always notified when a program fails to start. | The program "is notified": the wrong subject |

A refusal keeps its strength: "Blocked for safety: a standard user could change what this task runs." stays as it
is, because the reader must not mistake it for a warning.

## Paragraphs of the user guide

**A sentence with three ideas and an aside in the middle.**

- Before: If a standard user could have changed the list (for example because a program created that folder before
  StartAsAdmin was installed), or someone edited the file by hand, the service moves the list aside to
  `tasks.json.quarantined-<date>`, starts nothing from it and repairs the folder permissions.
- After: The service sets the list aside if a standard user could have changed it, or if someone edited the file by
  hand. A standard user can change the list, for example, when a program created that folder before StartAsAdmin
  was installed. The service then moves the list to `tasks.json.quarantined-<date>`, starts nothing from it, and
  repairs the folder permissions.

**A list of reasons written as one sentence with semicolons.**

- Before: The Review step also shows **notes** that do not block the task: the program is a script host (cmd,
  PowerShell, rundll32…) that runs whatever its command says; a data file in the arguments (a log or settings file)
  can be changed by a standard user; or the task came from a **per-user** startup entry, which any program you run
  could have added.
- After: The Review step also shows **notes**, which do not block the task. A note appears in these cases:
  - The program is a script host (cmd, PowerShell, rundll32…), which runs whatever its command says.
  - A standard user can change a data file in the arguments, such as a log or settings file.
  - The task came from a **per-user** startup entry. Any program that you run could have added such an entry.

**A question used as a heading for an instruction.**

- Before: **Changed the Admin password?** Click the key button next to the account …
- After: **If you changed the Admin password**, click the key button next to the account …

**A thing that "is notified".**

- Before: A program that **fails to start** is always notified (*Could not start …* with the reason), whatever this
  setting says.
- After: If a program **fails to start**, you always get a notification, whatever this setting says. That
  notification says *Could not start …* and gives the reason.

## List items and table cells of the user guide

| Before | After | Habit |
|---|---|---|
| the service runs in the background as SYSTEM, from Program Files; | The service runs in the background as SYSTEM, from Program Files. | One long sentence split by semicolons |
| at logon it waits each program's delay and starts it as the Admin account … | At logon, the service waits for the delay of each program, then starts the program as the Admin account … | "it" for two nouns; a stacked possessive |
| \| **Help** \| This guide. \| | \| **Help** \| Shows this guide. \| | No verb |
| \| Enabled \| Disabled tasks are kept but not started. \| | \| Enabled \| StartAsAdmin keeps a disabled task, but does not start it. \| | Nobody acts |
| *RunOnce* entries cannot be disabled, only deleted. | You can't disable a *RunOnce* entry, only delete it. | Nobody acts |

A path, a key or an example in brackets at the **end** of a sentence is fine, as in "… a fingerprint (SHA-256 hash)
of the program". It is the aside in the middle of a sentence that breaks the reading.

## Texts that stay short

Buttons, menu items, page titles, column headings, check box labels and tooltips are phrases, not sentences.
"Restart as administrator", "Install service", "Failures (7 days)" and "Move to StartAsAdmin: start it elevated
without a UAC prompt" are right as they are.

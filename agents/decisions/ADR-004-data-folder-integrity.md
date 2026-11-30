# ADR-004 — Integrity of the task list: ownership guard, not encryption

**Status:** accepted (2026-11-30)

## Context
The service (LocalSystem) starts every program in `tasks.json` as an administrator. A program running
as a *standard user* on the same machine wants admin rights; adding or editing a task would give it them.

Ideas considered: encrypting each line, or a hash per line.
- A plain hash per line: whoever can edit the line can recompute the hash. No protection.
- Encryption: hides content (not secret anyway) but does not stop tampering.
- A keyed hash (HMAC): only as safe as the place the key is stored. A place a standard user cannot
  read could just as well hold `tasks.json`. DPAPI *LocalMachine* scope is decryptable by every local user.
  Per-line signatures still allow deleting, reordering and putting back an old signed file.

The real boundary is the file system ACL, and it had a hole: `%ProgramData%` lets any user create
folders and they become the **owner**. An owner can always rewrite the ACL, and replacing the ACL (what
`SecureDirectory` did) does not change the owner. A user who pre-creates `Otools.net\StartAsAdmin` before the
service is installed keeps control of it; owning `Otools.net` would let them rename the data folder away and
put a forged one in its place.

## Decision
`DataFolderGuard` runs at service start, after privileges are enabled (`SeTakeOwnershipPrivilege`) and
before the pipe server or orchestrator read anything:

1. **Vendor folder** (`%ProgramData%\Otools.net`): an untrusted owner, or untrusted entries with delete /
   delete-child / change-permissions / take-ownership, are repaired (owner → SYSTEM, those rights stripped,
   ACL protected). Creating sub-folders stays allowed for sibling Otools.net apps. A link here is removed.
2. **Data folder and `secure\`**: links removed; owner → SYSTEM; protected ACL (SYSTEM + Administrators,
   `secure\` SYSTEM only).
3. **Every object inside** (no link following): untrusted owner or untrusted write/delete/re-permission
   rights → owner → SYSTEM and ACL reset to inherited. Links are removed.
4. **Quarantine**: if the data folder itself, `tasks.json`/`tasks.json.tmp`, or any link was unsafe, the
   task list is moved to `tasks.json.quarantined-<UTC stamp>` and the service starts with no tasks.
   History and other files are only repaired.
5. **Detection**: each finding is a Warning and the quarantine an Error in the Application event log
   (source `Otools.net.StartAsAdmin`); `GetStatus` returns the quarantined files and the Dashboard shows an alert
   until an administrator deletes them.

"Trusted" = SYSTEM, Administrators, TrustedInstaller (`DataFolderTrust`). Individual admin accounts are
not trusted by SID: objects they create get the Administrators group as owner when elevated.

## Consequences
- No key management, and admins can still restore a backup (an elevated copy is owned by Administrators).
- Extra layer, added later: `TaskListSeal` keeps the SHA-256 of `tasks.json` in the SYSTEM-only `secure\tasks.seal`.
  No key or HMAC is needed: the seal is stored where a standard user cannot write, which is exactly what a key
  would have needed. The seal is two-phase (old + pending hash) so a crash mid-save never rejects the service's
  own list. A list without a seal (upgrade) is adopted on first read. A mismatch at start quarantines the list
  (guard) and at run time refuses it (`InvalidDataException`; logon starts nothing). Cost: an administrator can no
  longer hand-edit or restore `tasks.json`; tasks are changed through the app.
- The guard only protects the list itself. Programs *in* the list are covered by `ExecutableTrustChecker`
  and the follow-up items in `docs/PLAN.md` (arguments, pinned hashes, elevated-app hijacking).

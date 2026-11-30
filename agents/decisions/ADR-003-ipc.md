# ADR-003 — UI ↔ Service communication: named pipe, JSON lines

**Status:** accepted (2026-11-30)

- Pipe `Otools.Net.StartAsAdmin` with ACL: SYSTEM + Administrators full, Authenticated Users read/write, Network denied.
- One request per connection: a single JSON line `PipeRequest` → a single JSON line `PipeResponse`.
- Read commands are allowed for any local user. Commands that change state or start processes
  require the client to be an **elevated administrator**; the server checks it by impersonating the
  client (`RunAsClient`) and testing `WindowsPrincipal.IsInRole(Administrators)` (a filtered UAC token
  has the Administrators SID as deny-only, so it fails the check).
- The service owns all state in `%ProgramData%\Otools.net\StartAsAdmin` (ACL: SYSTEM + Administrators).

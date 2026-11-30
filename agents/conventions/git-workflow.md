# Git workflow

- Default branch: `main` (initial commit 1432e10, 2026-11-30). Remote `origin`:
  https://github.com/otools-net/StartAsAdmin
- Commit identity: `Miguel <dev@otools.net>` (set in the repo's local git config; the global email is a
  personal one and must not appear in this repo's history).
- Commit only when the user asks. Never commit `agents/local-environment.md`, credentials or `artifacts/`.
- Small, focused commits; message format: `<area>: <imperative summary>` (e.g. `service: add logon orchestrator`).
- Versions are git tags `vMAJOR.MINOR.PATCH` (SemVer, read by MinVer); pushing a tag publishes a GitHub
  release. Tag and push only when the user asks. See [versioning.md](versioning.md).
- CI: `.github/workflows/ci.yml` (build + zero-warning gate + tests on push to `main` and on pull requests).

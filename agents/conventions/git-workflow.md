# Git workflow

- Default branch: `main` (initial commit 59d480b, 2026-11-30). No remote configured yet.
- Commit only when the user asks. Never commit `agents/local-environment.md`, credentials or `artifacts/`.
- Small, focused commits; message format: `<area>: <imperative summary>` (e.g. `service: add logon orchestrator`).
- Versions are git tags `vMAJOR.MINOR.PATCH` (SemVer, read by MinVer); pushing a tag publishes a GitHub
  release. Tag and push only when the user asks. See [versioning.md](versioning.md).
- CI: `.github/workflows/ci.yml` (build + zero-warning gate + tests on push to `main` and on pull requests).

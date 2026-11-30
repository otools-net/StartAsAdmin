# AGENTS.md — start here

Index and critical rules for AI agents working on **Otools.Net.StartAsAdmin**.
Detailed knowledge lives under [`agents/`](agents/). Keep this file short.

## 1. Critical rules (read before doing anything)

1. **Read `agents/local-environment.md` first.** It is git-ignored and holds facts about *this* machine
   (SDK paths, test accounts, quirks). If it does not exist, copy
   [`agents/local-environment.template.md`](agents/local-environment.template.md) to it and fill it in.
   Any machine-specific path or finding goes there, **never** in committed files.
2. **Update [`docs/PLAN.md`](docs/PLAN.md)** when you finish or start a step (`[x]` done, `[~]` in progress, `[ ]` pending).
3. **Record reusable gotchas** in [`agents/findings.md`](agents/findings.md) (committed, machine-independent).
4. **The product requirement that trumps all others:** managed admin apps must start elevated at logon
   **without any UAC dialog**. Never launch them through `ShellExecute`/`runas`. See
   [`agents/decisions/ADR-001-launch-modes.md`](agents/decisions/ADR-001-launch-modes.md).
5. All code lives under the `Otools.Net.StartAsAdmin` namespace.
6. Builds must have **zero warnings** (Sonar + .NET analyzers). Release builds treat warnings as errors.
   Follow [`agents/conventions/coding-standards.md`](agents/conventions/coding-standards.md).
7. Security: the service runs as LocalSystem. Never add a pipe command that changes behaviour without
   the elevated-admin check. See [`agents/architecture/security.md`](agents/architecture/security.md).
8. **Every functionality has tests.** New feature or fix → tests in `tests/` in the same change
   (pure logic in `*.Core.Tests`, Windows integrations in `*.Infrastructure.Tests` against temporary
   registry keys/folders, view models in `*.App.Tests`). Things that cannot be automated (real logon,
   UAC, SYSTEM service) go to the manual checklist in `docs/PLAN.md`.
9. Commit only when the user asks.
10. **No telemetry.** The .NET SDK and the test runner opt-outs (`DOTNET_CLI_TELEMETRY_OPTOUT=1`,
    `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`) are set in CI, in every `build/` script and as user environment
    variables on the dev machine. Keep them in any new workflow or script; never add telemetry to the product.

## 2. Quick commands

```powershell
dotnet build Otools.Net.StartAsAdmin.slnx            # debug build
dotnet build Otools.Net.StartAsAdmin.slnx -c Release # zero-warning gate
dotnet test --solution Otools.Net.StartAsAdmin.slnx   # Microsoft.Testing.Platform runner (global.json)
./build/smoke-test.ps1                                # Debug UI smoke test: renders all pages + wizard steps, reports binding errors
./build/publish.ps1 [-SelfContained]                  # artifacts/publish/StartAsAdmin (app + service\ + Help\)
./build/publish.ps1 -Portable [-SelfContained]        # artifacts/publish/StartAsAdmin-portable/StartAsAdmin.exe (single file)
bash build/diag.sh <project|slnx>                     # build and print unique warnings/errors only
./build/package-release.ps1 [-SkipSelfContained]          # artifacts/release: versioned exe + zip + SHA256SUMS (what a release publishes)
./agents/tools/screenshots.ps1                        # refresh README screenshots in docs/images (sample data)
```

Verifying UI changes without seeing the screen: after a Debug build run `./build/smoke-test.ps1`. It exits
non-zero and prints `logs\binding-errors.log` / `app-errors.log` if any binding error or exception occurred.

## 3. Index

| Topic | File |
|---|---|
| Machine-specific facts (git-ignored) | `agents/local-environment.md` |
| Gotchas & findings | [agents/findings.md](agents/findings.md) |
| Plan & progress | [docs/PLAN.md](docs/PLAN.md) |
| Architecture overview | [agents/architecture/overview.md](agents/architecture/overview.md) |
| How elevated launch works (no UAC) | [agents/architecture/service-launch.md](agents/architecture/service-launch.md) |
| Security model | [agents/architecture/security.md](agents/architecture/security.md) |
| Coding standards / Sonar | [agents/conventions/coding-standards.md](agents/conventions/coding-standards.md) |
| Git workflow | [agents/conventions/git-workflow.md](agents/conventions/git-workflow.md) |
| Versioning (SemVer from git tags), CI and releases | [agents/conventions/versioning.md](agents/conventions/versioning.md) |
| Reusable agent tools (screenshots, …) — new tools go here | [agents/tools/](agents/tools/README.md) |
| Startup sources (registry, folders, tasks) | [agents/domain/startup-sources.md](agents/domain/startup-sources.md) |
| Architecture decisions | [agents/decisions/](agents/decisions/) |
| User documentation | [README.md](README.md), [docs/user-guide/](docs/user-guide/) |

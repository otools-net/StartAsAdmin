# Coding standards (Sonar-aligned, human-readable)

Enforced by `SonarAnalyzer.CSharp`, `AnalysisLevel=latest-recommended`, `.editorconfig` and
`TreatWarningsAsErrors` in Release. A Debug build must also show **0 warnings** before you finish.

## Readability rules
- One public type per file; file name = type name. File-scoped namespaces.
- Methods ≤ ~30 lines; cognitive complexity ≤ 15 (Sonar S3776). Extract well-named private methods.
- Guard clauses first, then the happy path. No nested `if` deeper than 3 levels.
- No magic numbers/strings: use named `const`s or a dedicated constants class (e.g. `Win32Constants`).
- Names describe intent: `LaunchElevatedInUserSession`, not `DoLaunch2`.
- Prefer immutable `record`s for data, `sealed` classes by default.
- `async` all the way; suffix `Async`; pass `CancellationToken` through.
- Public APIs get XML `<summary>` docs (CS1591 is suppressed to avoid noise on trivial members, but write them for anything non-obvious).
- Comments explain **why**, not what. Win32 quirks get a link to the docs or to `agents/findings.md`.
- Never swallow exceptions silently: log them, or convert to a result with a user-readable message.

## Folder and project naming
- Folders use the **short** name: `src/App`, `src/Core`, `src/Infrastructure`, `src/Service`,
  `tests/<Project>.Tests`.
- Project files, assembly names and namespaces keep the **full** name `Otools.Net.StartAsAdmin.<Project>`
  (`RootNamespace` comes from the project file name, so do not rename the `.csproj` files).
- New sub-folders inside a project map to namespace segments (`src/Infrastructure/Launching` →
  `Otools.Net.StartAsAdmin.Infrastructure.Launching`).

## Layering
- `Core`: models, abstractions, pure logic. No WPF, no registry, no P/Invoke.
- `Infrastructure`: everything that touches Windows (registry, files, Task Scheduler, P/Invoke).
- `Service`: hosting, logon orchestration, pipe server. Thin.
- `App`: WPF views + view models (CommunityToolkit.Mvvm). Views contain no logic beyond UI glue.

## Interop
- `LibraryImport` (source-generated) + `SafeHandle` subclasses; no raw `IntPtr` leaks.
- Win32 naming inside `Interop/` folders is allowed (editorconfig relaxes naming rules there).

## Suppressing a rule
Only with a justification: `[SuppressMessage("...", "Sxxxx", Justification = "...")]`, never a blanket NoWarn.

# Versioning and releases

StartAsAdmin follows [Semantic Versioning 2.0](https://semver.org/): `MAJOR.MINOR.PATCH[-prerelease]`.

## Where the version comes from

There is **no version number in any file**. [MinVer](https://github.com/adamralph/minver) (referenced in
`Directory.Build.props`) computes it from git tags at build time:

| Git state | Version |
|---|---|
| Commit tagged `v1.2.0` | `1.2.0` |
| 3 commits after `v1.2.0` | `1.2.1-alpha.0.3` |
| Commit tagged `v1.3.0-beta.1` | `1.3.0-beta.1` |
| No tag yet | `0.2.0-alpha.0.<commits>` (`MinVerMinimumMajorMinor` = 0.2) |

MinVer sets `InformationalVersion` (`1.2.0+<commit>`), `FileVersion` (`1.2.0.0`) and `AssemblyVersion`
(`1.0.0.0`, major only). **Read the version with `Core.ProductVersion.Of(assembly)`**, never with
`AssemblyName.Version` (it only carries the major). The app shows it in Settings → About; the service reports
it through `GetStatus`.

Builds need the git history: CI checks out with `fetch-depth: 0`. A source zip without `.git` builds
`0.2.0-alpha.0`.

## Starting the next version

Raise `MinVerMinimumMajorMinor` in `Directory.Build.props` to the version being worked on (it is **0.2** since
v0.1.0). Every commit after the last tag then builds `0.2.0-alpha.0.N` instead of `0.1.1-alpha.0.N`; a commit that
carries a tag always builds exactly that tag. Tagging `v0.2.0` makes the release.

## Which number to bump

- **MAJOR**: incompatible change for existing installs, e.g. the task list or credential storage format
  changes without migration, the pipe protocol breaks between app and service, or a supported Windows version
  is dropped.
- **MINOR**: new functionality that keeps existing installs working (new page, new launch option, new setting).
- **PATCH**: bug fixes, text and documentation changes, dependency updates.
- **Pre-release**: `-alpha.N` (incomplete), `-beta.N` (feature-complete, testing), `-rc.N` (release candidate).

While the major version is 0, anything may change; the first public stable release is `v1.0.0`.

## Releasing

1. `main` is green in CI and the manual checklist in `docs/PLAN.md` is done for the changes.
2. Tag the commit and push the tag (only when the user asks):
   ```powershell
   git tag -a v1.2.0 -m "StartAsAdmin 1.2.0"
   git push origin v1.2.0
   ```
3. `.github/workflows/release.yml` checks the tag is SemVer, builds (zero warnings), runs the tests, runs
   `build/package-release.ps1` and creates the GitHub release with the assets below and the notes from
   `build/release-notes.md` plus GitHub's generated change list. Tags with `-` become pre-releases.

| Asset | Contents |
|---|---|
| `StartAsAdmin-<v>-portable.exe` | Single file, framework-dependent (~17 MB) |
| `StartAsAdmin-<v>-portable-selfcontained.exe` | Single file with the .NET runtime (~185 MB) |
| `StartAsAdmin-<v>-win-x64.zip` | Folder layout (app + `service\` + `Help\`) |
| `SHA256SUMS.txt` | SHA-256 of every asset |

Every CI run on `main` or a pull request also uploads the portable exe and the zip as a workflow artifact
(`StartAsAdmin-<version>`, kept 14 days) for testing before a release.

A wrong tag that was already pushed: delete the release and the tag on GitHub, fix, and tag again. Never
reuse a version that was downloadable.

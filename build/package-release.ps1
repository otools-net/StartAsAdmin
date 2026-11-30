<#
.SYNOPSIS
  Builds the release assets into artifacts\release\ with SemVer file names and SHA-256 checksums.
.DESCRIPTION
  The version comes from the git tag (MinVer, see agents/conventions/versioning.md). Produces:
    StartAsAdmin-<version>-portable.exe                one file, needs the .NET 10 Desktop Runtime
    StartAsAdmin-<version>-portable-selfcontained.exe  one file, runs on any 64-bit Windows 10/11
    StartAsAdmin-<version>-win-x64.zip                 the folder layout (app + service\ + Help\)
    SHA256SUMS.txt
  Used by .github/workflows/release.yml and runnable locally. -SkipSelfContained leaves out the large
  self-contained exe (CI builds on every push use it).
.EXAMPLE
  ./build/package-release.ps1
  ./build/package-release.ps1 -SkipSelfContained
#>
param(
    [switch]$SkipSelfContained
)

$ErrorActionPreference = 'Stop'
# No usage data to Microsoft from the .NET SDK or the test runner (see AGENTS.md).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
$repo = Split-Path $PSScriptRoot -Parent
$publish = Join-Path $PSScriptRoot 'publish.ps1'
$release = Join-Path $repo 'artifacts\release'
if (Test-Path $release) { Remove-Item $release -Recurse -Force }
New-Item -ItemType Directory -Force $release | Out-Null

function Get-ProductVersion([string]$file) {
    # MinVer writes the SemVer version (plus "+commit" build metadata) into the product version.
    ((Get-Item $file).VersionInfo.ProductVersion -split '\+')[0]
}

# Folder layout, framework-dependent.
& $publish | Out-Host
$folder = Join-Path $repo 'artifacts\publish\StartAsAdmin'
$version = Get-ProductVersion (Join-Path $folder 'StartAsAdmin.exe')
Write-Output "Version $version"
Compress-Archive -Path (Join-Path $folder '*') -DestinationPath (Join-Path $release "StartAsAdmin-$version-win-x64.zip")

# Portable single file, framework-dependent.
$portable = Join-Path $repo 'artifacts\publish\StartAsAdmin-portable\StartAsAdmin.exe'
& $publish -Portable | Out-Host
Copy-Item $portable (Join-Path $release "StartAsAdmin-$version-portable.exe")

if (-not $SkipSelfContained) {
    & $publish -Portable -SelfContained | Out-Host
    Copy-Item $portable (Join-Path $release "StartAsAdmin-$version-portable-selfcontained.exe")
}

$sums = Get-ChildItem $release -File | Sort-Object Name | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name
}
Set-Content -Path (Join-Path $release 'SHA256SUMS.txt') -Value $sums -Encoding ascii

Write-Output ''
Get-ChildItem $release -File | Sort-Object Name | ForEach-Object { '{0,-55} {1,8:N1} MB' -f $_.Name, ($_.Length / 1MB) }
if ($env:GITHUB_OUTPUT) { "version=$version" | Out-File $env:GITHUB_OUTPUT -Append -Encoding utf8 }

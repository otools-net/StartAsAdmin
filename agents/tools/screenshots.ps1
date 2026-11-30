<#
.SYNOPSIS
  Refreshes the README screenshots in docs/images from a Debug build, using built-in sample data.
.DESCRIPTION
  Runs "StartAsAdmin.exe --screenshots <folder>" (Debug builds only). The app replaces the service, startup
  entries and settings with generic sample data (src/App/Diagnostics/DemoData.cs), so nothing from this
  machine appears in the pictures and the real settings are not touched. Every page and wizard step is
  rendered in a light and a dark variant (fixed green accent, rounded corners, soft shadow).

  By default only the pictures the README uses ($ReadmeImages) are kept in docs/images. -All keeps every
  page and wizard step (useful to pick new ones; then add them to $ReadmeImages).
  Needs an interactive desktop session (windows are shown briefly).
.EXAMPLE
  ./agents/tools/screenshots.ps1
  ./agents/tools/screenshots.ps1 -All -Output $env:TEMP\shots
#>
param(
    [string]$Output = (Join-Path $PSScriptRoot '..\..\docs\images'),
    [switch]$All,
    [int]$TimeoutSeconds = 180
)

$ErrorActionPreference = 'Stop'
# No usage data to Microsoft from the .NET SDK or the test runner (see AGENTS.md).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
$ReadmeImages = @('dashboard', 'managed-tasks', 'startup-entries', 'settings', 'wizard-setup-2', 'wizard-setup-6', 'wizard-task-5')

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$Output = [System.IO.Path]::GetFullPath($Output)
& dotnet build (Join-Path $repo 'src\App\Otools.Net.StartAsAdmin.App.csproj') --configuration Debug --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Debug build failed.' }

$exe = Join-Path $repo 'src\App\bin\Debug\net10.0-windows\StartAsAdmin.exe'
$process = Start-Process $exe -ArgumentList '--screenshots', "`"$Output`"" -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    throw "Screenshots did not finish within $TimeoutSeconds s."
}

if (-not $All) {
    Get-ChildItem $Output -Filter *.png |
        Where-Object { $ReadmeImages -notcontains ($_.BaseName -replace '-(light|dark)$', '') } |
        Remove-Item -Force
}

Get-ChildItem $Output -Filter *.png | Sort-Object Name | ForEach-Object { '{0,-40} {1,6:N0} KB' -f $_.Name, ($_.Length / 1KB) }

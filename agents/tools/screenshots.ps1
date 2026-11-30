<#
.SYNOPSIS
  Refreshes the README screenshots in docs/images from a Debug build, using built-in sample data.
.DESCRIPTION
  Runs "StartAsAdmin.exe --screenshots <folder> --language <code>" (Debug builds only) once per UI language. The
  app replaces the service, startup entries and settings with generic sample data (src/App/Diagnostics/DemoData.cs),
  so nothing from this machine appears in the pictures and the real settings are not touched. Every page and
  wizard step is rendered in a light and a dark variant (fixed green accent, rounded corners, soft shadow).

  English pictures go to <Output> (used by README.md), the others to <Output>\<code> (README.es.md, README.ru.md).
  By default only the pictures the READMEs use ($ReadmeImages) are kept. -All keeps every page and wizard step
  (useful to pick new ones; then add them to $ReadmeImages).
  Needs an interactive desktop session (windows are shown briefly).
.EXAMPLE
  ./agents/tools/screenshots.ps1                      # en, es and ru
  ./agents/tools/screenshots.ps1 -Language ru
  ./agents/tools/screenshots.ps1 -All -Output $env:TEMP\shots
#>
param(
    [string]$Output = (Join-Path $PSScriptRoot '..\..\docs\images'),
    # UI languages to render (src/Core/Localization/UiLanguages.cs); English is the default README's.
    [string[]]$Language = @('en', 'es', 'ru'),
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
foreach ($code in $Language) {
    $folder = if ($code -eq 'en') { $Output } else { Join-Path $Output $code }
    $process = Start-Process $exe -ArgumentList '--screenshots', "`"$folder`"", '--language', $code -PassThru
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force
        throw "Screenshots ($code) did not finish within $TimeoutSeconds s."
    }

    if (-not $All) {
        Get-ChildItem $folder -Filter *.png |
            Where-Object { $ReadmeImages -notcontains ($_.BaseName -replace '-(light|dark)$', '') } |
            Remove-Item -Force
    }

    Write-Output "[$code] $folder"
    Get-ChildItem $folder -Filter *.png | Sort-Object Name | ForEach-Object { '  {0,-40} {1,6:N0} KB' -f $_.Name, ($_.Length / 1KB) }
}

<#
.SYNOPSIS
  Renders every page and wizard step of a Debug build and reports XAML binding errors and crashes.
.DESCRIPTION
  Runs "StartAsAdmin.exe --smoke-test --language <code>" (Debug builds only) once per UI language, waits for it to
  exit, then prints %LOCALAPPDATA%\Otools.net\StartAsAdmin\logs\binding-errors.log and app-errors.log.
  Exit code 0 = no errors; 1 = binding errors or exceptions were logged; 2 = the app did not exit in time.
.EXAMPLE
  ./build/smoke-test.ps1                 # English, Spanish and Russian
  ./build/smoke-test.ps1 -Language ru    # Russian only
#>
param(
    [string]$Configuration = 'Debug',
    [int]$TimeoutSeconds = 90,
    # UI languages to render (src/Core/Localization/UiLanguages.cs).
    [string[]]$Language = @('en', 'es', 'ru')
)

$ErrorActionPreference = 'Stop'
# No usage data to Microsoft from the .NET SDK or the test runner (see AGENTS.md).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
$repo = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $repo "src\App\bin\$Configuration\net10.0-windows\StartAsAdmin.exe"
$logFolder = Join-Path $env:LOCALAPPDATA 'Otools.net\StartAsAdmin\logs'
$bindingLog = Join-Path $logFolder 'binding-errors.log'
$errorLog = Join-Path $logFolder 'app-errors.log'

if (-not (Test-Path $exe)) { throw "Build the app first: $exe not found." }

$failed = $false
foreach ($code in $Language) {
    foreach ($log in $bindingLog, $errorLog) { if (Test-Path $log) { Remove-Item $log -Force } }

    $process = Start-Process $exe -ArgumentList '--smoke-test', '--language', $code -PassThru
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force
        Write-Output "Smoke test ($code) did not finish within $TimeoutSeconds s."
        exit 2
    }

    $languageFailed = $false
    foreach ($log in $bindingLog, $errorLog) {
        if ((Test-Path $log) -and (Get-Item $log).Length -gt 0) {
            $languageFailed = $true
            Write-Output "---- [$code] $log"
            Get-Content $log
        }
    }

    if ($languageFailed) { $failed = $true } else { Write-Output "[$code] no binding errors, no exceptions." }
}

if ($failed) { exit 1 }
Write-Output 'Smoke test passed in every language.'
exit 0

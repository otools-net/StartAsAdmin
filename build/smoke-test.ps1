<#
.SYNOPSIS
  Renders every page and wizard step of a Debug build and reports XAML binding errors and crashes.
.DESCRIPTION
  Runs "StartAsAdmin.exe --smoke-test" (Debug builds only), waits for it to exit, then prints
  %LOCALAPPDATA%\Otools\StartAsAdmin\logs\binding-errors.log and app-errors.log.
  Exit code 0 = no errors; 1 = binding errors or exceptions were logged; 2 = the app did not exit in time.
#>
param(
    [string]$Configuration = 'Debug',
    [int]$TimeoutSeconds = 90
)

$ErrorActionPreference = 'Stop'
# No usage data to Microsoft from the .NET SDK or the test runner (see AGENTS.md).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
$repo = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $repo "src\App\bin\$Configuration\net10.0-windows\StartAsAdmin.exe"
$logFolder = Join-Path $env:LOCALAPPDATA 'Otools\StartAsAdmin\logs'
$bindingLog = Join-Path $logFolder 'binding-errors.log'
$errorLog = Join-Path $logFolder 'app-errors.log'

if (-not (Test-Path $exe)) { throw "Build the app first: $exe not found." }
foreach ($log in $bindingLog, $errorLog) { if (Test-Path $log) { Remove-Item $log -Force } }

$process = Start-Process $exe -ArgumentList '--smoke-test' -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    Write-Output "Smoke test did not finish within $TimeoutSeconds s."
    exit 2
}

$failed = $false
foreach ($log in $bindingLog, $errorLog) {
    if ((Test-Path $log) -and (Get-Item $log).Length -gt 0) {
        $failed = $true
        Write-Output "---- $log"
        Get-Content $log
    }
}

if ($failed) { exit 1 }
Write-Output 'Smoke test passed: no binding errors, no exceptions.'
exit 0

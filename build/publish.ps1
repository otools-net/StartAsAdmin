<#
.SYNOPSIS
  Publishes StartAsAdmin (app + service) into one folder ready to copy to another PC.
.DESCRIPTION
  Output: artifacts\publish\StartAsAdmin\
            StartAsAdmin.exe        the desktop app (run it, the setup wizard installs everything)
            Help\*.md               the user guide
            service\                the Windows service binaries
  Framework-dependent by default (needs the .NET 10 Desktop Runtime). Use -SelfContained to bundle the runtime.
.EXAMPLE
  ./build/publish.ps1
  ./build/publish.ps1 -SelfContained
#>
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$output = Join-Path $repo 'artifacts\publish\StartAsAdmin'
$selfContainedValue = if ($SelfContained) { 'true' } else { 'false' }

if (Test-Path $output) { Remove-Item $output -Recurse -Force }

function Publish-Project([string]$project, [string]$destination) {
    dotnet publish (Join-Path $repo $project) `
        --configuration $Configuration `
        --runtime $Runtime `
        --self-contained $selfContainedValue `
        --output $destination `
        -p:DebugType=none
    if ($LASTEXITCODE -ne 0) { throw "Publishing $project failed." }
}

Publish-Project 'src\App\Otools.Net.StartAsAdmin.App.csproj' $output
Publish-Project 'src\Service\Otools.Net.StartAsAdmin.Service.csproj' (Join-Path $output 'service')

Write-Output ''
Write-Output "Published to $output"
Write-Output 'Next: copy the folder to the target PC, run StartAsAdmin.exe and follow the setup wizard.'

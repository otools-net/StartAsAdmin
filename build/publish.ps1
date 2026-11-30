<#
.SYNOPSIS
  Publishes StartAsAdmin (app + service), as a folder or as a single portable exe.
.DESCRIPTION
  Folder (default): artifacts\publish\StartAsAdmin\
            StartAsAdmin.exe        the desktop app (run it, the setup wizard installs everything)
            Help\*.md               the user guide
            LICENSE.txt             the MIT license
            service\                the Windows service binaries

  -Portable: artifacts\publish\StartAsAdmin-portable\StartAsAdmin.exe — one file. It embeds the folder
  layout above as a zip: run it from anywhere, and "Install" extracts that layout into Program Files (the
  installed copy is a normal folder, so the elevated app and the SYSTEM service never load DLLs that
  single-file extraction would put in a user-writable %TEMP%).

  Framework-dependent by default (needs the .NET 10 Desktop Runtime). -SelfContained bundles the runtime
  (much larger, runs on any 64-bit Windows 10/11).
.EXAMPLE
  ./build/publish.ps1
  ./build/publish.ps1 -SelfContained
  ./build/publish.ps1 -Portable
  ./build/publish.ps1 -Portable -SelfContained
#>
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [switch]$SelfContained,
    [switch]$Portable
)

$ErrorActionPreference = 'Stop'
# No usage data to Microsoft from the .NET SDK or the test runner (see AGENTS.md).
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:TESTINGPLATFORM_TELEMETRY_OPTOUT = '1'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$repo = Split-Path $PSScriptRoot -Parent
$appProject = Join-Path $repo 'src\App\Otools.Net.StartAsAdmin.App.csproj'
$serviceProject = Join-Path $repo 'src\Service\Otools.Net.StartAsAdmin.Service.csproj'
# Flags, not "--self-contained false": with PublishSingleFile the CLI ignored the "false" and bundled the runtime.
$selfContainedFlag = if ($SelfContained) { '--self-contained' } else { '--no-self-contained' }

function Reset-Folder([string]$path) {
    if (Test-Path $path) { Remove-Item $path -Recurse -Force }
    New-Item -ItemType Directory -Force $path | Out-Null
}

function Publish-Project([string]$project, [string]$destination, [string[]]$extra = @()) {
    # Framework-dependent and self-contained publishes share obj\, and the cached apphost (whose runtime search
    # differs between the two, see AppHostDotNetSearch) is not rebuilt when only the mode changes. A stale one
    # gave a self-contained service that could not find its runtime and never started.
    $objFolder = Join-Path (Split-Path $project -Parent) "obj\$Configuration"
    if (Test-Path $objFolder) {
        Get-ChildItem $objFolder -Recurse -File -Filter 'apphost*.exe' | Remove-Item -Force
    }
    $arguments = @(
        'publish', $project,
        '--configuration', $Configuration,
        '--runtime', $Runtime,
        $selfContainedFlag,
        '--output', $destination,
        '-p:DebugType=none'
    ) + $extra
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Publishing $project failed." }
}

function Publish-Folder([string]$output) {
    Reset-Folder $output
    Publish-Project $appProject $output
    Publish-Project $serviceProject (Join-Path $output 'service')
}

if (-not $Portable) {
    $output = Join-Path $repo 'artifacts\publish\StartAsAdmin'
    Publish-Folder $output
    Write-Output ''
    Write-Output "Published to $output"
    Write-Output 'Next: copy the folder to the target PC, run StartAsAdmin.exe and follow the setup wizard.'
    return
}

# 1. The normal folder layout, zipped: this is what "Install" puts into Program Files.
$staging = Join-Path $repo 'artifacts\obj\portable'
$layout = Join-Path $staging 'layout'
$payload = Join-Path $staging 'StartAsAdmin.Payload.zip'
Publish-Folder $layout
if (Test-Path $payload) { Remove-Item $payload -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory($layout, $payload, [System.IO.Compression.CompressionLevel]::Optimal, $false)

# 2. The app as one exe with the zip embedded.
$output = Join-Path $repo 'artifacts\publish\StartAsAdmin-portable'
Reset-Folder $output
$singleFile = @(
    '-p:PublishSingleFile=true',
    "-p:PortablePayload=$payload",
    '-p:PublishDocumentationFiles=false',
    '-p:PublishReferencesDocumentationFiles=false'
    # SatelliteResourceLanguages (en;es;ru, Directory.Build.props) keeps the UI translations in the bundle.
)
if ($SelfContained) {
    # WPF's native DLLs are not part of a self-contained app's managed bundle: extract them at start.
    $singleFile += '-p:IncludeNativeLibrariesForSelfExtract=true', '-p:EnableCompressionInSingleFile=true'
}
Publish-Project $appProject $output $singleFile

$files = @(Get-ChildItem $output -Recurse -File)
if ($files.Count -ne 1) {
    throw "The portable build should be a single file but contains: $($files.Name -join ', ')"
}

$sizeMb = [math]::Round($files[0].Length / 1MB, 1)
Write-Output ''
Write-Output "Published $($files[0].FullName) ($sizeMb MB)"
Write-Output 'Next: copy StartAsAdmin.exe to the target PC, run it and follow the setup wizard.'

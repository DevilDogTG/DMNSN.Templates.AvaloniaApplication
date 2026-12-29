<#
.SYNOPSIS
    Builds a Velopack Windows installer (Setup.exe + Portable.zip) for local use.

.DESCRIPTION
    1. Publishes the app as a self-contained win-x64 single binary.
    2. Installs the Velopack CLI (vpk) as a global tool if missing, at the pinned version.
    3. Runs `vpk pack` to produce Setup.exe, Portable.zip, <id>-<version>-full.nupkg and the
       feed file releases.<channel>.json.

    CI does the same on a Windows Jenkins agent (see cicd/jenkins/Jenkinsfile). Run this on a dev
    box to test the installer locally, or while no such agent is available.

.PARAMETER Configuration
    Build configuration to publish. Default: Release.

.PARAMETER Channel
    Velopack channel to pack for. Default: the one CI would pick for the version in version.json -
    'beta' for a pre-release version (X.Y.Z-something), else 'win' (the stable channel).

.EXAMPLE
    # From the repository root:
    .\packaging\windows\build-installer.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Channel
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot   = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
# The project name (rewritten at scaffold time), the installer id (keep equal to PACK_ID in
# cicd/jenkins/Jenkinsfile), the program file without extension (keep equal to <AssemblyName> in
# the app csproj) and the vpk version (keep equal to the Velopack package in
# Directory.Packages.props).
$appName    = 'DMNSN.Templates.AvaloniaApplication'
$packId     = 'PACK_ID_DEFAULT'
$exeName    = 'EXE_NAME_DEFAULT'
$vpkVersion = '1.2.0'
$appCsproj  = Join-Path $repoRoot "src\$appName\$appName.csproj"
$publishDir = Join-Path $repoRoot 'publish-win'
$outDir     = Join-Path $repoRoot 'out-win'

$version = (Get-Content (Join-Path $repoRoot 'version.json') | ConvertFrom-Json).version
if (-not $Channel) {
    $Channel = if ($version -match '-') { 'beta' } else { 'win' }
}
Write-Host "Building installer for $packId $version (channel $Channel)" -ForegroundColor Cyan

Write-Host "`nPublishing (self-contained win-x64)..." -ForegroundColor Cyan
# Start from an empty folder: publish deletes nothing, so a program file of an earlier build (say,
# from before a rename) would pass the check below and be packed.
if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
# dotnet looks for global.json (the SDK pin) from the current directory up, not from the project.
Push-Location $repoRoot
try {
    dotnet publish $appCsproj `
        --configuration $Configuration `
        --runtime win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:DebugType=embedded `
        --output $publishDir
} finally {
    Pop-Location
}
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

if (-not (Test-Path (Join-Path $publishDir "$exeName.exe"))) {
    throw "$exeName.exe is not in $publishDir - `$exeName must equal <AssemblyName> in $appCsproj"
}

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    Write-Host "`nInstalling Velopack CLI (vpk $vpkVersion)..." -ForegroundColor Cyan
    dotnet tool install --global vpk --version $vpkVersion
    if ($LASTEXITCODE -ne 0) { throw 'Failed to install vpk' }
}

# Full packages only (--delta None): every update replaces the whole version, and no earlier
# release has to be on disk to pack this one.
Write-Host "`nPacking installer..." -ForegroundColor Cyan
# vpk refuses a version that is already in the output folder, so a rebuild needs an empty one.
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
vpk pack `
    --packId   $packId `
    --packVersion $version `
    --packDir  $publishDir `
    --mainExe  "$exeName.exe" `
    --icon     (Join-Path $repoRoot "src\$appName\Assets\app-icon.ico") `
    --channel  $Channel `
    --delta    None `
    --outputDir $outDir
if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed' }

Write-Host "`nInstaller artefacts in: $outDir" -ForegroundColor Green
Get-ChildItem $outDir | ForEach-Object { Write-Host "  $($_.Name)" }

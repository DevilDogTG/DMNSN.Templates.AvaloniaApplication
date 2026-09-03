<#
.SYNOPSIS
    Builds a Velopack Windows installer (Setup.exe + Portable.zip) for local use.

.DESCRIPTION
    1. Publishes the app as a self-contained win-x64 single binary.
    2. Installs the Velopack CLI (vpk) as a global tool if missing.
    3. Runs `vpk pack` to produce Setup.exe, <id>-<version>-full.nupkg and RELEASES.

    CI does the same on a Windows Jenkins agent (see cicd/jenkins/Jenkinsfile). Run this on a dev
    box while that agent does not yet exist, or to test the installer locally.

.EXAMPLE
    # From the repository root:
    .\packaging\windows\build-installer.ps1
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot   = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$appName    = 'DMNSN.Templates.AvaloniaApplication'   # sourceName - rewritten at scaffold time
$appCsproj  = Join-Path $repoRoot "src\$appName\$appName.csproj"
$publishDir = Join-Path $repoRoot 'publish-win'
$outDir     = Join-Path $repoRoot 'out-win'

$version = (Get-Content (Join-Path $repoRoot 'version.json') | ConvertFrom-Json).version
Write-Host "Building installer for $appName $version" -ForegroundColor Cyan

Write-Host "`nPublishing (self-contained win-x64)..." -ForegroundColor Cyan
dotnet publish $appCsproj `
    --configuration $Configuration `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:DebugType=embedded `
    --output $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }

if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) {
    Write-Host "`nInstalling Velopack CLI (vpk)..." -ForegroundColor Cyan
    dotnet tool install --global vpk
    if ($LASTEXITCODE -ne 0) { throw 'Failed to install vpk' }
}

Write-Host "`nPacking installer..." -ForegroundColor Cyan
vpk pack `
    --packId   $appName `
    --packVersion $version `
    --packDir  $publishDir `
    --mainExe  "$appName.exe" `
    --icon     (Join-Path $repoRoot "src\$appName\Assets\app-icon.ico") `
    --outputDir $outDir
if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed' }

Write-Host "`nInstaller artefacts in: $outDir" -ForegroundColor Green
Get-ChildItem $outDir | ForEach-Object { Write-Host "  $($_.Name)" }

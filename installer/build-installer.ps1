<#
.SYNOPSIS
    Build the DiskSpace Windows installer (Inno Setup) for release 0.0.1.

.DESCRIPTION
    1. `dotnet publish` the WPF app as a self-contained win-x64 build into artifacts/publish.
    2. Compile installer/DiskSpace.iss with Inno Setup (ISCC.exe).
    3. Write dist/DiskSpace-<Version>-Setup.exe.

.PARAMETER Version
    Version to stamp on the app and installer. Default 0.0.1.

.PARAMETER SelfContained
    Self-contained publish (bundles .NET 10 runtime). Default $true.
    Set $false for a smaller, framework-dependent build (requires .NET 10 Desktop Runtime on target).

.PARAMETER Configuration
    Build configuration. Default Release.

.EXAMPLE
    pwsh installer/build-installer.ps1
.EXAMPLE
    pwsh installer/build-installer.ps1 -Version 0.0.1 -SelfContained:$true
#>
[CmdletBinding()]
param(
    [string]$Version = '0.0.1',
    [bool]$SelfContained = $true,
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root      = Split-Path -Parent $PSScriptRoot
$project   = Join-Path $root 'DiskSpace.csproj'
$iss       = Join-Path $PSScriptRoot 'DiskSpace.iss'
$publish   = Join-Path $root 'artifacts\publish'
$dist      = Join-Path $root 'dist'
$setupName = "DiskSpace-$Version-Setup"

if (-not (Test-Path $project)) { throw "Project not found: $project" }

# --- Locate Inno Setup compiler (ISCC.exe) ---------------------------------
$candidates = [System.Collections.Generic.List[string]]::new()
$isccCmd = Get-Command 'iscc' -ErrorAction SilentlyContinue
if ($null -ne $isccCmd) { $candidates.Add($isccCmd.Source) }
if ($env:LOCALAPPDATA) { $candidates.Add((Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')) }
$programFilesX86 = ${env:ProgramFiles(x86)}
if ($programFilesX86) { $candidates.Add((Join-Path $programFilesX86 'Inno Setup 6\ISCC.exe')) }
if ($env:ProgramFiles) { $candidates.Add((Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')) }

$iscc = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1

if (-not $iscc) {
    throw "Inno Setup 6 (ISCC.exe) not found. Install it: winget install JRSoftware.InnoSetup"
}

Write-Host "==> ISCC: $iscc"
Write-Host "==> Version: $Version  SelfContained: $SelfContained  RID: $Runtime"

# --- Clean ------------------------------------------------------------------
foreach ($dir in @($publish, $dist)) {
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    New-Item -ItemType Directory -Path $dir -Force | Out-Null
}

# --- Publish ----------------------------------------------------------------
$sc = if ($SelfContained) { 'true' } else { 'false' }
Write-Host "==> dotnet publish -> $publish"
& dotnet publish $project `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained $sc `
    --output $publish `
    -p:Version=$Version `
    -p:AssemblyVersion="${Version}.0" `
    -p:FileVersion="${Version}.0" `
    -p:InformationalVersion=$Version `
    -p:IncludeSourceRevisionInInformationalVersion=false
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed ($LASTEXITCODE)" }

# Make sure the app icon is available to the installer.
$assetsSrc = Join-Path $root 'Assets\App.ico'
$assetsDst = Join-Path $publish 'Assets\App.ico'
if (Test-Path $assetsSrc) {
    New-Item -ItemType Directory -Path (Split-Path $assetsDst) -Force | Out-Null
    Copy-Item $assetsSrc $assetsDst -Force
}

# --- Compile installer ------------------------------------------------------
Write-Host "==> ISCC compile -> $dist\$setupName.exe"
& $iscc `
    "/DAppVersion=$Version" `
    "/DSourceDir=$publish" `
    "/DOutputDir=$dist" `
    "/DOutputBaseFilename=$setupName" `
    $iss
if ($LASTEXITCODE -ne 0) { throw "Inno Setup (ISCC) failed ($LASTEXITCODE)" }

$setup = Join-Path $dist "$setupName.exe"
if (-not (Test-Path $setup)) { throw "Installer not produced: $setup" }

$sizeMb = [math]::Round((Get-Item $setup).Length / 1MB, 1)
Write-Host ""
Write-Host "==> Done: $setup ($sizeMb MB)"
Write-Host "    Version $Version, self-contained=$SelfContained, RID=$Runtime"

<#
.SYNOPSIS
  Builds VoxSelect, runs the test harness, and creates the portable ZIP and per-user installer.

.EXAMPLE
  .\scripts\build.ps1
  .\scripts\build.ps1 -SkipTests -NoInstaller
  .\scripts\build.ps1 -DotnetPath .\.tools\dotnet\dotnet.exe -NuGetConfig .\.tools\NuGet.Config
#>
[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$Version = "",
    [switch]$SkipTests,
    [switch]$NoInstaller,
    [string]$DotnetPath = "",
    [string]$NuGetConfig = "",
    [string]$UpdatePrivateKeyPath = "",
    [ValidateSet("None", "Store", "Sideload")]
    [string]$MsixMode = "None",
    [string]$StoreIdentityName = "",
    [string]$StorePublisher = "",
    [string]$StorePublisherDisplayName = "Piesong",
    [string]$StoreIdentityConfig = "",
    [string]$MsixArchitecture = "x64",
    [string]$MsixCertificatePath = "",
    [switch]$MsixSelfSign,
    [switch]$MsixAllowPlaceholder
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $Version) {
    $projectText = Get-Content "src\VoxSelect\VoxSelect.csproj" -Raw
    $match = [regex]::Match($projectText, "<Version>([^<]+)</Version>")
    if (-not $match.Success) {
        throw "Could not read <Version> from src\VoxSelect\VoxSelect.csproj."
    }
    $Version = $match.Groups[1].Value
}

$dotnet = if ($DotnetPath) { (Resolve-Path $DotnetPath).Path } else { "dotnet" }
$restoreArgs = @()
if ($NuGetConfig) {
    $restoreArgs = @("--configfile", (Resolve-Path $NuGetConfig).Path)
}

Write-Host "VoxSelect $Version - building $Configuration" -ForegroundColor Cyan
& $dotnet build "src\VoxSelect\VoxSelect.csproj" -c $Configuration @restoreArgs
if ($LASTEXITCODE -ne 0) { throw "Application build failed." }

if (-not $SkipTests) {
    Write-Host "Building and running tests" -ForegroundColor Cyan
    & $dotnet build "tests\VoxSelect.Tests\VoxSelect.Tests.csproj" -c $Configuration @restoreArgs
    if ($LASTEXITCODE -ne 0) { throw "Test build failed." }
    & "tests\VoxSelect.Tests\bin\$Configuration\net48\VoxSelect.Tests.exe"
    if ($LASTEXITCODE -ne 0) { throw "Tests failed." }
}

$dist = Join-Path $root "dist"
if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }
$installDir = Join-Path $dist "VoxSelect-install"
$portableDir = Join-Path $dist "VoxSelect-portable"
New-Item -ItemType Directory -Path $installDir, $portableDir -Force | Out-Null

$output = "src\VoxSelect\bin\$Configuration\net48"
if (-not (Test-Path (Join-Path $output "VoxSelect.exe"))) {
    throw "VoxSelect.exe was not produced."
}

Get-ChildItem $output -File |
    Where-Object { $_.Extension -notin @(".pdb", ".xml") } |
    Copy-Item -Destination $installDir -Force
Copy-Item "README.md", "LICENSE", "THIRD-PARTY-NOTICES.md" -Destination $installDir -Force
Copy-Item "$installDir\*" -Destination $portableDir -Recurse -Force
Set-Content -Path (Join-Path $portableDir "portable.marker") `
    -Value "Portable mode: settings and logs stay in the data folder." -Encoding UTF8

$zip = Join-Path $dist "VoxSelect-Portable-$Version.zip"
Compress-Archive -Path (Join-Path $portableDir "*") -DestinationPath $zip -CompressionLevel Optimal
Write-Host "Portable archive: $zip" -ForegroundColor Green

if (-not $NoInstaller) {
    $isccCandidates = @(
        "C:\Users\Public\InnoSetup6\ISCC.exe",
        (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe",
        "C:\Users\Public\InnoSetup7\ISCC.exe",
        (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 7\ISCC.exe"),
        "C:\Program Files (x86)\Inno Setup 7\ISCC.exe",
        "C:\Program Files\Inno Setup 7\ISCC.exe"
    )
    $iscc = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) {
        Write-Warning "Inno Setup (ISCC.exe) was not found. Install it or run with -NoInstaller."
    }
    else {
        Write-Host "Compiling per-user installer" -ForegroundColor Cyan
        Push-Location "installer"
        try {
            & $iscc "/DMyAppVersion=$Version" "VoxSelect.iss"
            if ($LASTEXITCODE -ne 0) { throw "Inno Setup compilation failed." }
        }
        finally {
            Pop-Location
        }
    }
}

if ($MsixMode -ne "None") {
    Write-Host "Building MSIX ($MsixMode)" -ForegroundColor Cyan
    $msixArgs = @{
        Mode = $MsixMode
        Version = $Version
        Architecture = $MsixArchitecture
        OutputDirectory = "dist"
        PublisherDisplayName = $StorePublisherDisplayName
    }
    if ($StoreIdentityName) { $msixArgs.IdentityName = $StoreIdentityName }
    if ($StorePublisher) { $msixArgs.Publisher = $StorePublisher }
    if ($StoreIdentityConfig) { $msixArgs.IdentityConfig = (Resolve-Path $StoreIdentityConfig).Path }
    if ($MsixCertificatePath) { $msixArgs.CertificatePath = (Resolve-Path $MsixCertificatePath).Path }
    if ($MsixSelfSign) { $msixArgs.SelfSign = $true }
    if ($MsixAllowPlaceholder) { $msixArgs.AllowPlaceholder = $true }
    & "packaging\make-msix.ps1" @msixArgs
    if ($LASTEXITCODE -ne 0) { throw "MSIX packaging failed." }
}

Write-Host "Creating update manifest" -ForegroundColor Cyan
$manifestArgs = @{
    Version = $Version
    OutputDirectory = $dist
}
if ($UpdatePrivateKeyPath) {
    $manifestArgs.PrivateKeyPath = (Resolve-Path $UpdatePrivateKeyPath).Path
}
& "scripts\create-release-manifest.ps1" @manifestArgs
if ($LASTEXITCODE -ne 0) { throw "Update manifest creation failed." }

$checksums = Join-Path $dist "SHA256SUMS.txt"
Get-ChildItem $dist -File |
    Where-Object { $_.Extension -in @(".zip", ".exe") } |
    Sort-Object Name |
    ForEach-Object {
        $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $($_.Name)"
    } | Set-Content $checksums -Encoding ASCII

Write-Host ""
Write-Host "Artifacts in ${dist}:" -ForegroundColor Cyan
Get-ChildItem $dist -File | ForEach-Object {
    Write-Host ("  {0}  ({1:N0} bytes)" -f $_.Name, $_.Length)
}

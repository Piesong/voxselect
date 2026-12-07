<#
.SYNOPSIS
  Interactive helper for a Microsoft Store MSIX submission.

  It asks for the three values from Partner Center > Product identity, writes a
  gitignored packaging/store-identity.json, builds the unsigned Store package,
  and runs the local preflight checks.

.EXAMPLE
  .\scripts\build-store-msix.ps1
#>
[CmdletBinding()]
param(
    [string]$IdentityName = "",
    [string]$Publisher = "",
    [string]$PublisherDisplayName = "Piesong",
    [string]$Version = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not (Test-Path "dist\VoxSelect-install\VoxSelect.exe")) {
    throw "Build the payload first: .\scripts\build.ps1 -NoInstaller"
}

# Read the version from the csproj unless the caller explicitly overrides it.
# Never hard-code a release version here: the previous default caused a 1.2.0
# payload to be packaged as VoxSelect-1.1.0-x64-store.msix.
if (-not $Version) {
    $project = Get-Content "src\VoxSelect\VoxSelect.csproj" -Raw
    $match = [regex]::Match($project, "<Version>([^<]+)</Version>")
    if (-not $match.Success) { throw "Could not read <Version> from the csproj." }
    $Version = $match.Groups[1].Value
}
Write-Host "Packaging version: $Version" -ForegroundColor DarkGray

if (-not $IdentityName) {
    $IdentityName = Read-Host "Partner Center > Product identity > Package/Identity/Name"
}
if (-not $Publisher) {
    $Publisher = Read-Host "Partner Center > Product identity > Publisher (full CN=... DN)"
}
if (-not $PublisherDisplayName) {
    $PublisherDisplayName = Read-Host "Partner Center > Publisher display name"
}

$IdentityName = $IdentityName.Trim()
$Publisher = $Publisher.Trim()
$PublisherDisplayName = $PublisherDisplayName.Trim()
if (-not $IdentityName -or -not $Publisher -or -not $PublisherDisplayName) {
    throw "All three identity values are required."
}

$config = [ordered]@{
    identityName = $IdentityName
    publisher = $Publisher
    publisherDisplayName = $PublisherDisplayName
}
$configPath = "packaging\store-identity.json"
$config | ConvertTo-Json | Set-Content $configPath -Encoding UTF8
Write-Host "Wrote $configPath (gitignored)." -ForegroundColor DarkGray

& ".\packaging\make-msix.ps1" -Mode Store -IdentityConfig $configPath -Version $Version
if ($LASTEXITCODE -ne 0) { throw "MSIX packaging failed." }

$msix = Join-Path "dist" "VoxSelect-$Version-x64-store.msix"
& ".\scripts\validate-store-package.ps1" `
    -Msix $msix `
    -IdentityName $IdentityName `
    -Publisher $Publisher `
    -PublisherDisplayName $PublisherDisplayName
if ($LASTEXITCODE -ne 0) { throw "Store preflight failed; fix the errors above before uploading." }

Write-Host ""
Write-Host "Upload this file to Partner Center > Packages:" -ForegroundColor Green
Write-Host "  $((Resolve-Path $msix).Path)"
Write-Host "Keep it unsigned; Microsoft signs it during ingestion." -ForegroundColor Yellow

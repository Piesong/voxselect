<#
.SYNOPSIS
  Signs the built EXE/installer/MSIX with an Authenticode certificate.

.EXAMPLE
  $pwd = Read-Host -AsSecureString "PFX password"
  .\scripts\sign-artifacts.ps1 -PfxPath .\codesign.pfx -Password $pwd
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$PfxPath,
    [System.Security.SecureString]$Password = $null,
    [string[]]$Files = @(),
    [string]$TimestampUrl = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not (Test-Path $PfxPath)) { throw "PFX not found: $PfxPath" }
if ($Files.Count -eq 0) {
    $project = Get-Content "src\VoxSelect\VoxSelect.csproj" -Raw
    $match = [regex]::Match($project, "<Version>([^<]+)</Version>")
    $version = if ($match.Success) { $match.Groups[1].Value } else { "1.1.0" }
    $Files = @(
        "dist\VoxSelect-Setup-$version.exe",
        "dist\VoxSelect-install\VoxSelect.exe"
    ) | Where-Object { Test-Path $_ }
    $Files += Get-ChildItem "dist\*.msix" -File -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
}
$Files = @($Files | Where-Object { Test-Path $_ })
if ($Files.Count -eq 0) { throw "No artifacts to sign." }

function Find-SignTool {
    $local = Get-ChildItem ".tools\sdkbuildtools\bin" -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "\\x64\\" } |
        Select-Object -First 1
    if ($local) { return $local.FullName }
    $kits = "C:\Program Files (x86)\Windows Kits\10\bin"
    if (Test-Path $kits) {
        $found = Get-ChildItem $kits -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match "\\x64\\" } |
            Select-Object -First 1
        if ($found) { return $found.FullName }
    }
    $cmd = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    throw "signtool.exe not found. Install the Windows SDK build tools."
}

$signtool = Find-SignTool
$passwordPlain = $null
if ($Password) {
    $passwordPlain = [System.Net.NetworkCredential]::new("", $Password).Password
}
if (-not $passwordPlain) { throw "A PFX password is required." }

foreach ($file in $Files) {
    Write-Host "Signing $file" -ForegroundColor Cyan
    & $signtool sign /fd SHA256 /tr $TimestampUrl /td SHA256 /f $PfxPath /p $passwordPlain $file
    if ($LASTEXITCODE -ne 0) { throw "Signing failed for $file" }
    & $signtool verify /pa /v $file
    if ($LASTEXITCODE -ne 0) { throw "Signature verification failed for $file" }
}

Write-Host "All artifacts signed and verified." -ForegroundColor Green

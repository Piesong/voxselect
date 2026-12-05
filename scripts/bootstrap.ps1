<#
.SYNOPSIS
  Checks the Windows build prerequisites. It does not modify system settings.

.NOTES
  If the .NET 8 SDK is missing, install it from:
    https://dotnet.microsoft.com/download/dotnet/8.0
  Inno Setup 7 is optional and only needed to compile the installer:
    https://jrsoftware.org/isdl.php
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

function Test-DotnetSdk {
    try {
        $sdks = & dotnet --list-sdks 2>$null
        return ($sdks | Where-Object { $_ -match "^8\.0\." }).Count -gt 0
    }
    catch {
        return $false
    }
}

Write-Host "VoxSelect build prerequisites" -ForegroundColor Cyan
if (Test-DotnetSdk) {
    $version = (& dotnet --version).Trim()
    Write-Host "  .NET SDK: OK ($version)" -ForegroundColor Green
}
else {
    Write-Warning "  .NET 8 SDK not found. Install it from https://dotnet.microsoft.com/download/dotnet/8.0"
}

$iscc = @(
    "C:\Users\Public\InnoSetup6\ISCC.exe",
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
    "C:\Users\Public\InnoSetup7\ISCC.exe",
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 7\ISCC.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($iscc) {
    Write-Host "  Inno Setup: OK ($iscc)" -ForegroundColor Green
}
else {
    Write-Warning "  Inno Setup not found. The portable ZIP can still be built with -NoInstaller."
}

Write-Host ""
Write-Host "Next: .\scripts\build.ps1"
Write-Host "Tests only: .\scripts\test.ps1"

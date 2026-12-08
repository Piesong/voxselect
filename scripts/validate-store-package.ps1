<#
.SYNOPSIS
  Checks an MSIX before uploading it to Partner Center.

  It verifies the identity values, required image files, and declared languages
  that Partner Center commonly rejects. It is a local preflight check, not a
  replacement for WACK or Partner Center validation.

.EXAMPLE
  .\scripts\validate-store-package.ps1 `
    -Msix .\dist\VoxSelect-1.1.0-x64-store.msix `
    -IdentityName "12345Piesong.VoxSelect" `
    -Publisher "CN=12345678-1234-1234-1234-123456789012" `
    -PublisherDisplayName "Piesong"
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Msix,
    [string]$IdentityName = "",
    [string]$Publisher = "",
    [string]$PublisherDisplayName = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$package = (Resolve-Path $Msix).Path
$stage = Join-Path (Resolve-Path "dist").Path ("validate-" + [Guid]::NewGuid().ToString("N"))

$makeappx = Get-ChildItem ".tools\sdkbuildtools\bin" -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "\\x64\\" } |
    Select-Object -First 1
if (-not $makeappx) {
    $cmd = Get-Command makeappx.exe -ErrorAction SilentlyContinue
    if ($cmd) { $makeappx = Get-Item $cmd.Source }
}
if (-not $makeappx) { throw "MakeAppx.exe not found." }

try {
    & $makeappx.FullName unpack /p $package /d $stage /o | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "MakeAppx unpack failed." }

    [xml]$manifest = Get-Content (Join-Path $stage "AppxManifest.xml") -Raw
    $identity = $manifest.Package.Identity
    $properties = $manifest.Package.Properties
    $visual = $manifest.Package.Applications.Application.VisualElements
    $defaultTile = $visual.DefaultTile
    $splash = $visual.SplashScreen

    $errors = New-Object System.Collections.Generic.List[string]

    if ($IdentityName -and $identity.Name -ne $IdentityName) {
        $errors.Add("Identity Name is '$($identity.Name)', expected '$IdentityName'.")
    }
    if ($Publisher -and $identity.Publisher -ne $Publisher) {
        $errors.Add("Publisher is '$($identity.Publisher)', expected '$Publisher'.")
    }
    if ($PublisherDisplayName -and $properties.PublisherDisplayName -ne $PublisherDisplayName) {
        $errors.Add("PublisherDisplayName is '$($properties.PublisherDisplayName)', expected '$PublisherDisplayName'.")
    }
    if ($identity.Name -match "PASTE|REPLACE|YOUR_|^VoxSelect\.Test$|^Example") {
        $errors.Add("Identity Name still looks like a placeholder: $($identity.Name)")
    }
    if ($identity.Publisher -match "PASTE|REPLACE|YOUR_|^CN=VoxSelect Test$") {
        $errors.Add("Publisher still looks like a placeholder: $($identity.Publisher)")
    }

    if (-not (Test-Path (Join-Path $stage "resources.pri"))) {
        $errors.Add("resources.pri is missing; Desktop Bridge packages need it for language/image resolution.")
    }
    if (-not (Test-Path (Join-Path $stage "VoxSelectStartup.exe"))) {
        $errors.Add("VoxSelectStartup.exe is missing; packaged startupTask cannot launch.")
    }
    if (-not (Test-Path (Join-Path $stage "VoxSelectStartup.exe.config"))) {
        $errors.Add("VoxSelectStartup.exe.config is missing.")
    }

    $resources = @($manifest.Package.Resources.Resource)
    if ($resources.Count -eq 0) {
        $errors.Add("No <Resources> language is declared.")
    }
    if (-not ($resources | Where-Object { $_.Language -eq "en-us" })) {
        $errors.Add("The default language en-us is not declared first.")
    }

    $images = @(
        $properties.Logo,
        $visual.Square150x150Logo,
        $visual.Square44x44Logo,
        $defaultTile.Wide310x150Logo,
        $defaultTile.Square310x310Logo,
        $splash.Image
    ) | Where-Object { $_ }
    $expectedSizes = @{
        "StoreLogo.png"           = @(50, 50)
        "Square44x44Logo.png"     = @(44, 44)
        "Square150x150Logo.png"   = @(150, 150)
        "Square310x310Logo.png"   = @(310, 310)
        "Wide310x150Logo.png"     = @(310, 150)
        "SplashScreen.png"        = @(620, 300)
    }
    Add-Type -AssemblyName System.Drawing
    foreach ($image in $images) {
        $relative = $image -replace '/', '\'
        $path = Join-Path $stage $relative
        if (-not (Test-Path $path)) {
            $errors.Add("Image is referenced by the manifest but missing from the package: $image")
            continue
        }

        $file = [System.IO.Path]::GetFileName($relative)
        if ($expectedSizes.ContainsKey($file)) {
            try {
                $bitmap = [System.Drawing.Image]::FromFile($path)
                try {
                    $expected = $expectedSizes[$file]
                    if ($bitmap.Width -ne $expected[0] -or $bitmap.Height -ne $expected[1]) {
                        $errors.Add("Image $image is $($bitmap.Width)x$($bitmap.Height); expected $($expected[0])x$($expected[1]).")
                    }
                }
                finally {
                    $bitmap.Dispose()
                }
            }
            catch {
                $errors.Add("Image $image is not a readable PNG: $($_.Exception.Message)")
            }
        }
    }

    Write-Host "Identity: $($identity.Name) / $($identity.Publisher) / $($properties.PublisherDisplayName)" -ForegroundColor Cyan
    Write-Host "Languages: $(($resources | ForEach-Object { $_.Language }) -join ', ')" -ForegroundColor Cyan
    Write-Host "Images checked: $($images.Count)" -ForegroundColor Cyan

    if ($errors.Count -gt 0) {
        Write-Host ""
        Write-Host "Preflight failed:" -ForegroundColor Red
        $errors | ForEach-Object { Write-Host " - $_" -ForegroundColor Red }
        exit 1
    }

    Write-Host ""
    Write-Host "PASS  identity, languages, and images look ready for Partner Center." -ForegroundColor Green
    Write-Host "This does not replace WACK or Store certification." -ForegroundColor DarkGray
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}

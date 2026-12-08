<#
.SYNOPSIS
  Builds an MSIX package for Microsoft Store submission or signed sideloading.

.EXAMPLE
  # Store submission: intentionally unsigned. Upload this .msix to Partner Center.
  .\packaging\make-msix.ps1 -Mode Store -IdentityName "YourStoreIdentity" -Publisher "CN=Your Publisher DN"

.EXAMPLE
  # Sideload build for local testing with a throwaway self-signed certificate.
  .\packaging\make-msix.ps1 -Mode Sideload -SelfSign

.EXAMPLE
  # Sideload build signed with your public code-signing certificate.
  .\packaging\make-msix.ps1 -Mode Sideload -CertificatePath .\codesign.pfx
#>
[CmdletBinding()]
param(
    [ValidateSet("Store", "Sideload")]
    [string]$Mode = "Store",
    [string]$Version = "",
    [string]$IdentityName = "",
    [string]$Publisher = "",
    [string]$PublisherDisplayName = "Piesong",
    [ValidateSet("x64", "arm64")]
    [string]$Architecture = "x64",
    [string]$OutputDirectory = "dist",
    [string]$CertificatePath = "",
    [System.Security.SecureString]$CertificatePassword = $null,
    [string]$IdentityConfig = "",
    [switch]$SelfSign,
    [switch]$AllowPlaceholder
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not $Version) {
    $project = Get-Content "src\VoxSelect\VoxSelect.csproj" -Raw
    $match = [regex]::Match($project, "<Version>([^<]+)</Version>")
    if (-not $match.Success) { throw "Could not read <Version> from the csproj." }
    $Version = $match.Groups[1].Value
}
$parts = $Version.Split(".")
while ($parts.Count -lt 4) { $parts += "0" }
$packageVersion = ($parts[0..3] -join ".")

if ($IdentityConfig) {
    $configPath = (Resolve-Path $IdentityConfig).Path
    $config = Get-Content $configPath -Raw | ConvertFrom-Json
    if ($config.identityName) { $IdentityName = [string]$config.identityName }
    if ($config.publisher) { $Publisher = [string]$config.publisher }
    if ($config.publisherDisplayName) { $PublisherDisplayName = [string]$config.publisherDisplayName }
}

if (-not $IdentityName) {
    if ($Mode -eq "Store" -and -not $AllowPlaceholder) {
        throw "Store mode requires -IdentityName from Partner Center > Product identity > Package/Identity/Name."
    }
    $IdentityName = if ($Mode -eq "Store") { "VoxSelect.Test" } else { "VoxSelect.Sideload" }
}
if (-not $Publisher) {
    if ($Mode -eq "Store" -and -not $AllowPlaceholder) {
        throw "Store mode requires -Publisher from Partner Center > Product identity > Publisher (full DN)."
    }
    $Publisher = if ($Mode -eq "Store") { "CN=VoxSelect Test" } else { "CN=VoxSelect Sideload" }
}

if ($Mode -eq "Store" -and -not $AllowPlaceholder) {
    if ($IdentityName -match "PASTE|REPLACE|YOUR_|^VoxSelect\.Test$|^Example" -or
        $Publisher -match "PASTE|REPLACE|YOUR_|^CN=VoxSelect Test$") {
        throw "Refusing to build a Store submission with placeholder identity values. " +
              "Copy Identity Name and Publisher from Partner Center, or pass -AllowPlaceholder for a local packaging test only."
    }
    if (-not $Publisher.StartsWith("CN=", [StringComparison]::OrdinalIgnoreCase)) {
        throw "Publisher must be the full DN from Partner Center, including 'CN='."
    }
}


$output = Join-Path $root $OutputDirectory
$stage = Join-Path $output "msix-staging-$Mode-$Architecture"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage -Force | Out-Null

$payload = Join-Path $root "dist\VoxSelect-install"
if (-not (Test-Path (Join-Path $payload "VoxSelect.exe"))) {
    throw "Build the app payload first: .\scripts\build.ps1"
}

Copy-Item "$payload\*" $stage -Recurse -Force
Copy-Item "packaging\Assets" $stage -Recurse -Force

# MSIX startupTask cannot pass command-line arguments. A second copy of the
# executable acts as the startup launcher; App.xaml.cs detects its file name and
# injects --autostart.
if (Test-Path (Join-Path $stage "VoxSelect.exe")) {
    Copy-Item (Join-Path $stage "VoxSelect.exe") (Join-Path $stage "VoxSelectStartup.exe") -Force
    if (Test-Path (Join-Path $stage "VoxSelect.exe.config")) {
        Copy-Item (Join-Path $stage "VoxSelect.exe.config") (Join-Path $stage "VoxSelectStartup.exe.config") -Force
    }
}
else {
    throw "VoxSelect.exe is missing from the MSIX payload."
}

$requiredAssets = @(
    "StoreLogo.png",
    "Square44x44Logo.png",
    "Square150x150Logo.png",
    "Square310x310Logo.png",
    "Wide310x150Logo.png",
    "SplashScreen.png"
)
$missingAssets = @($requiredAssets | Where-Object { -not (Test-Path (Join-Path $stage "Assets\$_")) })
if ($missingAssets.Count -gt 0) {
    throw "MSIX assets missing from the package stage: $($missingAssets -join ', '). " +
          "Partner Center will reject the package with 'cannot find image' errors."
}
$manifest = Get-Content "packaging\AppxManifest.template.xml" -Raw
$manifest = $manifest.Replace("{{IDENTITY_NAME}}", $IdentityName)
$manifest = $manifest.Replace("{{PUBLISHER}}", $Publisher)
$manifest = $manifest.Replace("{{VERSION}}", $packageVersion)
$manifest = $manifest.Replace("{{ARCHITECTURE}}", $Architecture)
$manifest = $manifest.Replace("{{PUBLISHER_DISPLAY_NAME}}", $PublisherDisplayName)
Set-Content -Path (Join-Path $stage "AppxManifest.xml") -Value $manifest -Encoding UTF8

Write-Host ""
Write-Host "Store identity used in this manifest:" -ForegroundColor Cyan
Write-Host "  Identity Name          : $IdentityName"
Write-Host "  Publisher              : $Publisher"
Write-Host "  PublisherDisplayName   : $PublisherDisplayName"
Write-Host "Compare all three with Partner Center > Product identity before uploading." -ForegroundColor Yellow
Write-Host ""

function Find-SdkTool([string]$name) {
    $candidates = @()
    $local = Get-ChildItem ".tools\sdkbuildtools\bin" -Recurse -Filter $name -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match "\\$Architecture\\" } |
        Select-Object -First 1
    if ($local) { $candidates += $local.FullName }
    $kits = "C:\Program Files (x86)\Windows Kits\10\bin"
    if (Test-Path $kits) {
        $candidates += (Get-ChildItem $kits -Recurse -Filter $name -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match "\\$Architecture\\" } |
            Select-Object -First 1).FullName
    }
    $fromPath = (Get-Command $name -ErrorAction SilentlyContinue).Source
    if ($fromPath) { $candidates += $fromPath }
    return $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
}

$makeappx = Find-SdkTool "makeappx.exe"
if (-not $makeappx) {
    throw "MakeAppx.exe was not found. Install the Windows SDK or Microsoft.Windows.SDK.BuildTools."
}

# Desktop Bridge / Store packages are expected to carry a resources.pri whose
# resource map name is the full package name. Compute the PublisherId with the
# documented Crockford-base32/SHA-256 algorithm so the name matches MakeAppx.
function Get-PublisherId([string]$publisher) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $hash = $sha.ComputeHash([System.Text.Encoding]::Unicode.GetBytes($publisher))
    }
    finally {
        $sha.Dispose()
    }

    $alphabet = "0123456789abcdefghjkmnpqrstvwxyz"
    $builder = New-Object System.Text.StringBuilder
    $buffer = 0
    $bits = 0
    foreach ($byte in $hash[0..7]) {
        $buffer = ($buffer -shl 8) -bor $byte
        $bits += 8
        while ($bits -ge 5) {
            $bits -= 5
            [void]$builder.Append($alphabet[($buffer -shr $bits) -band 31])
        }
    }
    if ($bits -gt 0) {
        [void]$builder.Append($alphabet[($buffer -shl (5 - $bits)) -band 31])
    }
    return $builder.ToString()
}

$publisherId = Get-PublisherId $Publisher
$packageFullName = "$IdentityName`_$packageVersion`_$Architecture`__$publisherId"
Write-Host "Package full name: $packageFullName" -ForegroundColor DarkGray

$makepri = Find-SdkTool "makepri.exe"
if ($makepri) {
    & $makepri new /pr $stage /cf "packaging\priconfig.xml" `
        /in $packageFullName `
        /of (Join-Path $stage "resources.pri") /o | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "MakePri failed while generating resources.pri."
    }
}
else {
    Write-Warning "MakePri.exe was not found; the package will not contain resources.pri. Partner Center may reject language/image resolution."
}

$suffix = if ($Mode -eq "Store") { "store" } else { "sideload" }
$msix = Join-Path $output "VoxSelect-$Version-$Architecture-$suffix.msix"
if (Test-Path $msix) { Remove-Item $msix -Force }

& $makeappx pack /d $stage /p $msix /o
if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed." }

if ($Mode -eq "Sideload" -and ($SelfSign -or $CertificatePath)) {
    $signtool = Find-SdkTool "signtool.exe"
    if (-not $signtool) { throw "SignTool.exe was not found." }

    $pfx = $CertificatePath
    $passwordPlain = $null
    if ($CertificatePassword) {
        $passwordPlain = [System.Net.NetworkCredential]::new("", $CertificatePassword).Password
    }

    if ($SelfSign) {
        $cert = New-SelfSignedCertificate `
            -Type Custom `
            -Subject $Publisher `
            -KeyUsage DigitalSignature `
            -FriendlyName "VoxSelect local MSIX test" `
            -CertStoreLocation "Cert:\CurrentUser\My" `
            -TextExtension @("2.5.29.37={text}1.3.6.1.5.5.7.3.3")
        $pfx = Join-Path $output "VoxSelect-dev-test.pfx"
        $cer = Join-Path $output "VoxSelect-dev-test.cer"
        $passwordPlain = [Guid]::NewGuid().ToString("N")
        $secure = ConvertTo-SecureString $passwordPlain -AsPlainText -Force
        Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $secure | Out-Null
        Export-Certificate -Cert $cert -FilePath $cer | Out-Null
        Write-Warning "Self-signed test package created. Trust $cer on the test machine before installing; never distribute this key."
    }

    if (-not $pfx -or -not (Test-Path $pfx)) { throw "A signing certificate is required for a sideload MSIX." }
    if (-not $passwordPlain) {
        if (-not $CertificatePassword) { throw "Provide -CertificatePassword for the signing certificate." }
    }

    & $signtool sign /fd SHA256 /f $pfx /p $passwordPlain $msix
    if ($LASTEXITCODE -ne 0) { throw "SignTool failed." }
}
elseif ($Mode -eq "Store") {
    Write-Host "Store package intentionally left unsigned. Microsoft Store signs it during ingestion." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "MSIX package: $msix" -ForegroundColor Green
Get-Item $msix | Select-Object Name, Length

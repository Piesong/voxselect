<#
.SYNOPSIS
  Creates update-manifest.json and an optional detached RSA-SHA256 signature.

  The app verifies update-manifest.sig against the exact manifest bytes using
  Branding.UpdateManifestPublicKeyXml. It never downloads or executes an update.
#>
[CmdletBinding()]
param(
    [string]$Version = "",
    [string]$OutputDirectory = "dist",
    [string]$PrivateKeyPath = "",
    [string]$PublicKeyOutputPath = ""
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

$assets = [ordered]@{}
Get-ChildItem $OutputDirectory -File |
    Where-Object { $_.Extension -in @(".zip", ".exe", ".msix", ".msixbundle") } |
    Sort-Object Name |
    ForEach-Object {
        $assets[$_.Name] = (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    }

$manifest = [ordered]@{
    version = $Version
    channel = "stable"
    publishedAt = (Get-Date).ToUniversalTime().ToString("O")
    assets = $assets
}
$json = $manifest | ConvertTo-Json -Depth 6
$manifestPath = Join-Path $OutputDirectory "update-manifest.json"
$signaturePath = Join-Path $OutputDirectory "update-manifest.sig"
[System.IO.File]::WriteAllText((Resolve-Path $OutputDirectory).Path + "\update-manifest.json", $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Manifest: $manifestPath" -ForegroundColor Green

if (-not $PrivateKeyPath) {
    $PrivateKeyPath = $env:VOXSELECT_UPDATE_PRIVATE_KEY_XML
}
if (-not $PrivateKeyPath -or -not (Test-Path $PrivateKeyPath)) {
    if (Test-Path $signaturePath) { Remove-Item $signaturePath -Force }
    Write-Warning "No private key supplied. Manifest is unsigned and will not be trusted by the app."
    exit 0
}

$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider
try {
    $rsa.PersistKeyInCsp = $false
    $rsa.FromXmlString((Get-Content $PrivateKeyPath -Raw))
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    $signature = $rsa.SignData($bytes, [System.Security.Cryptography.CryptoConfig]::MapNameToOID("SHA256"))
    [System.IO.File]::WriteAllText($signaturePath, [Convert]::ToBase64String($signature), (New-Object System.Text.UTF8Encoding($false)))
    $publicXml = $rsa.ToXmlString($false)
}
finally {
    $rsa.Dispose()
}

if ($PublicKeyOutputPath) {
    Set-Content -Path $PublicKeyOutputPath -Value $publicXml -Encoding UTF8
}
Write-Host "Signature: $signaturePath" -ForegroundColor Green
Write-Host "Public key XML (paste into Branding.UpdateManifestPublicKeyXml):" -ForegroundColor Cyan
Write-Host $publicXml

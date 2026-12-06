<#
.SYNOPSIS
  Generates an RSA key pair for detached update-manifest signatures.

  Keep the private XML offline (or in a GitHub Actions secret). Paste the public
  XML into Branding.UpdateManifestPublicKeyXml.
#>
[CmdletBinding()]
param(
    [string]$OutputDirectory = "dist\update-keys",
    [int]$KeySize = 3072
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider $KeySize
try {
    $rsa.PersistKeyInCsp = $false
    $private = $rsa.ToXmlString($true)
    $public = $rsa.ToXmlString($false)
}
finally {
    $rsa.Dispose()
}

$privatePath = Join-Path $OutputDirectory "voxselect-update-private.xml"
$publicPath = Join-Path $OutputDirectory "voxselect-update-public.xml"
Set-Content -Path $privatePath -Value $private -Encoding UTF8
Set-Content -Path $publicPath -Value $public -Encoding UTF8

Write-Host "Private key: $privatePath" -ForegroundColor Yellow
Write-Host "Public key:  $publicPath" -ForegroundColor Green
Write-Host "Store the private key as a secret and paste the public key into Branding.cs." -ForegroundColor Yellow

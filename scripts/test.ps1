[CmdletBinding()]
param(
    [string]$Configuration = "Release",
    [string]$DotnetPath = "",
    [string]$NuGetConfig = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$dotnet = if ($DotnetPath) { (Resolve-Path $DotnetPath).Path } else { "dotnet" }
$restoreArgs = @()
if ($NuGetConfig) {
    $restoreArgs = @("--configfile", (Resolve-Path $NuGetConfig).Path)
}

& $dotnet build "tests\VoxSelect.Tests\VoxSelect.Tests.csproj" -c $Configuration @restoreArgs
if ($LASTEXITCODE -ne 0) { throw "Test build failed." }

& "tests\VoxSelect.Tests\bin\$Configuration\net48\VoxSelect.Tests.exe"
exit $LASTEXITCODE

<#
.SYNOPSIS
  Launches VoxSelect and checks the main accessibility tree and page controls.

  This is a desktop smoke test, not a CI unit test. Run it in an interactive
  Windows 11 session (a VM is ideal) after building the app.

.EXAMPLE
  .\scripts\ui-smoke.ps1
  .\scripts\ui-smoke.ps1 -Executable "C:\Program Files\VoxSelect\VoxSelect.exe"
#>
[CmdletBinding()]
param(
    [string]$Executable = "src\VoxSelect\bin\Release\net48\VoxSelect.exe",
    [int]$TimeoutSeconds = 15,
    [int]$ProcessId = 0
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$exe = (Resolve-Path $Executable).Path

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

$launchedHere = $ProcessId -le 0
if ($launchedHere) {
    $process = Start-Process -FilePath $exe -PassThru
}
else {
    $process = Get-Process -Id $ProcessId -ErrorAction Stop
}
$result = 0
try {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $window = $null
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 300
        $process.Refresh()
        if ($process.HasExited) { throw "VoxSelect exited before showing a window." }
        if ($process.MainWindowHandle -ne 0) {
            $window = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
            if ($window) { break }
        }
    }

    if (-not $window) { throw "Timed out waiting for the VoxSelect window." }
    if ($window.Current.Name -ne "VoxSelect") { throw "Unexpected window title: $($window.Current.Name)" }

    $all = $window.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)

    $navItems = @($all | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ListItem })
    $buttons = @($all | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::Button })
    $comboBoxes = @($all | Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ComboBox })
    $rawKeys = @($all | Where-Object { $_.Current.Name -match '^L\.[A-Za-z]' })

    if ($navItems.Count -lt 6) { throw "Expected at least 6 navigation items, found $($navItems.Count)." }
    if ($buttons.Count -lt 3) { throw "Expected at least 3 buttons, found $($buttons.Count)." }
    if ($comboBoxes.Count -lt 1) { throw "Expected at least 1 combo box." }
    if ($rawKeys.Count -gt 0) { throw "UI exposes raw localization keys: $($rawKeys[0].Current.Name)" }

    Write-Host "PASS  window, navigation, buttons, combo boxes, and localized labels" -ForegroundColor Green
    Write-Host "      nav=$($navItems.Count) buttons=$($buttons.Count) combo=$($comboBoxes.Count)" -ForegroundColor DarkGray
}
catch {
    Write-Host "FAIL  $($_.Exception.Message)" -ForegroundColor Red
    $result = 1
}
finally {
    try {
        if ($launchedHere) {
            $process.Refresh()
            if (-not $process.HasExited) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
        }
    }
    catch {
        # Cleanup must not hide the result.
    }
}

exit $result

<#
.SYNOPSIS
  Captures localized Store screenshots from a running VoxSelect instance.

  The script switches the UI language through the real language picker, visits
  General / Reading / Shortcuts / Credits, and saves a 1920px-wide PNG per page.

.EXAMPLE
  .\scripts\capture-store-screenshots.ps1 -ProcessId (Get-Process VoxSelect).Id
#>
[CmdletBinding()]
param(
    [int]$ProcessId = 0,
    [string]$OutputRoot = "store\images",
    [int]$ScreenshotWidth = 1920
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class StoreShotNative {
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, IntPtr extra);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
"@
[StoreShotNative]::SetProcessDpiAwarenessContext([IntPtr](-4)) | Out-Null

if ($ProcessId -le 0) {
    $ProcessId = (Get-Process VoxSelect -ErrorAction Stop | Select-Object -First 1).Id
}
$process = Get-Process -Id $ProcessId -ErrorAction Stop
$hwnd = $process.MainWindowHandle
if ($hwnd -eq [IntPtr]::Zero) { throw "VoxSelect has no visible main window." }

$languages = [ordered]@{
    "en-US" = "English"
    "zh-CN" = "简体中文"
    "zh-TW" = "繁體中文"
    "ja-JP" = "日本語"
    "de-DE" = "Deutsch"
    "es-ES" = "Español"
    "fr-FR" = "Français"
    "pl-PL" = "Polski"
    "cs-CZ" = "Čeština"
    "ar-SA" = "العربية"
}
$pages = @(
    @{ Index = 0; Name = "01-general" },
    @{ Index = 1; Name = "02-reading" },
    @{ Index = 2; Name = "03-shortcuts" },
    @{ Index = 5; Name = "04-credits" }
)

function Get-Root {
    [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
}

function Click-Rect([System.Windows.Rect]$rect) {
    [StoreShotNative]::SetCursorPos([int]($rect.X + $rect.Width / 2), [int]($rect.Y + $rect.Height / 2)) | Out-Null
    [StoreShotNative]::mouse_event(2, 0, 0, 0, [IntPtr]::Zero)
    [StoreShotNative]::mouse_event(4, 0, 0, 0, [IntPtr]::Zero)
}

function Get-NavItems {
    $root = Get-Root
    $all = $root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    @($all | Where-Object {
        $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ListItem
    } | Sort-Object { $_.Current.BoundingRectangle.Y })
}

function Switch-Language([string]$displayName) {
    # The language picker lives on General; return there before switching.
    $nav = Get-NavItems
    if ($nav.Count -ge 1) {
        Click-Rect $nav[0].Current.BoundingRectangle
        Start-Sleep -Milliseconds 450
    }

    $root = Get-Root
    $combo = $root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition) |
        Where-Object { $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ComboBox } |
        Select-Object -First 1
    if (-not $combo) { throw "Language combo box not found." }
    Click-Rect $combo.Current.BoundingRectangle
    Start-Sleep -Milliseconds 450

    $root = Get-Root
    $item = $root.FindAll(
        [System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition) |
        Where-Object {
            $_.Current.ControlType -eq [System.Windows.Automation.ControlType]::ListItem -and
            $_.Current.Name -eq $displayName
        } |
        Select-Object -First 1
    if (-not $item) {
        # Close the popup before failing.
        Click-Rect $combo.Current.BoundingRectangle
        throw "Language item not found: $displayName"
    }
    Click-Rect $item.Current.BoundingRectangle
    Start-Sleep -Milliseconds 900
}

function Capture-Page([string]$locale, [string]$pageName) {
    $process.Refresh()
    if ($process.HasExited) { throw "VoxSelect exited during capture." }
    [StoreShotNative]::SetForegroundWindow($hwnd) | Out-Null
    Start-Sleep -Milliseconds 300

    $rect = New-Object StoreShotNative+RECT
    [StoreShotNative]::GetWindowRect($hwnd, [ref]$rect) | Out-Null
    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw "Invalid window rect." }

    $source = New-Object System.Drawing.Bitmap $width, $height
    $graphics = [System.Drawing.Graphics]::FromImage($source)
    try {
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $source.Size)
    }
    finally {
        $graphics.Dispose()
    }

    $targetHeight = [int][Math]::Round($height * $ScreenshotWidth / $width)
    $target = New-Object System.Drawing.Bitmap $ScreenshotWidth, $targetHeight
    $resize = [System.Drawing.Graphics]::FromImage($target)
    try {
        $resize.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $resize.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $resize.DrawImage($source, 0, 0, $ScreenshotWidth, $targetHeight)
    }
    finally {
        $resize.Dispose()
        $source.Dispose()
    }

    $directory = Join-Path $OutputRoot $locale
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    $path = Join-Path $directory ($pageName + ".png")
    $target.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $target.Dispose()
    Write-Host "  $path" -ForegroundColor DarkGray
}

[StoreShotNative]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 500

# Start from General.
$nav = Get-NavItems
if ($nav.Count -lt 6) { throw "Expected six navigation items, found $($nav.Count)." }
Click-Rect $nav[0].Current.BoundingRectangle
Start-Sleep -Milliseconds 500

foreach ($locale in $languages.Keys) {
    Write-Host "Capturing $locale ($($languages[$locale]))" -ForegroundColor Cyan
    Switch-Language $languages[$locale]
    foreach ($page in $pages) {
        $nav = Get-NavItems
        if ($nav.Count -lt 6) { throw "Navigation disappeared for $locale." }
        Click-Rect $nav[$page.Index].Current.BoundingRectangle
        Start-Sleep -Milliseconds 550
        Capture-Page $locale $page.Name
    }
}

Write-Host "Screenshots written under $OutputRoot" -ForegroundColor Green

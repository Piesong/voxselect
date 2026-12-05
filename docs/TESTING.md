# Testing

## Automated tests

The repository uses a dependency-free console harness instead of a test
framework. This keeps the build small and avoids adding a runtime/test NuGet
dependency.

```powershell
.\scripts\test.ps1
```

The harness covers:

- shortcut parsing, formatting, modifier validation, and aliases;
- settings normalization/clamping and per-language profile persistence;
- corrupt settings quarantine and recovery;
- SSML escaping (injection), pitch formatting, and chunking;
- version comparison for the updater;
- localization JSON parsing and English/Chinese key parity.

Expected output ends with:

```text
Passed: 10; Failed: 0
```

## Manual acceptance matrix

Test on a normal medium-integrity desktop session. Windows blocks SAPI and
synthetic input from low-integrity sandboxes, so do not run the scanner from a
restricted CI process.

| Area | Steps | Expected |
|---|---|---|
| First launch | Delete settings, run app | Window opens, voice selected, tray icon exists |
| Read shortcut | Select text in Notepad, press shortcut | Speech starts; status shows Reading |
| Stop shortcut | Start a long selection, press stop | Speech stops; status returns to Ready |
| Shortcut capture | Click a shortcut field, press `Ctrl+Shift+R` | Field updates; no read occurs while capturing |
| Conflict | Assign an already-used system shortcut | Friendly error; previous shortcut remains active |
| Voice test | Click Test voice | Speech plays; no SAPI error in log |
| Pitch | Set pitch +6, test | Speech has higher pitch; no SSML error |
| Per-language | Select an English and a Chinese voice, set different rates | Values reload per voice language |
| UI language | Switch English/简体中文 | All pages update immediately |
| Theme | Switch Windows app theme light/dark | UI updates; text remains readable |
| Close to tray | Enable, click close | Window hides; process remains; tray balloon |
| Exit on close | Disable, click close | Process exits |
| Startup | Enable Start with Windows | `HKCU\...\Run\VoxSelect` points to the exe with `--autostart` |
| Single instance | Launch a second copy while hidden | Second exits; first window appears |
| Updates | Click Check now with placeholder repo | "Not configured" message, no crash |
| Privacy | Read a selection; inspect log/settings | No selected text present |
| Portable | Run from a folder with `portable.marker` | `data\settings.json` and `data\logs` created |
| Installer | Run setup, verify app list | No UAC prompt; per-user path; uninstall works |
| Crash log | Simulate an unhandled exception in a debug build | Crash report in log folder; dialog points to logs |

## TTS smoke test without speakers

A WAV probe was used during development to confirm that SAPI applies
`<prosody pitch="+50%">`. To repeat it, use `System.Speech` with
`SetOutputToWaveFile` in a small console project and compare the fundamental
frequency of the generated audio. This is a development check, not part of the
shipped test harness (audio output is machine-dependent).

## UI smoke testing

Use Windows UI Automation to inspect names and invoke controls:

```powershell
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
$p = Get-Process VoxSelect
$root = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
$root.FindAll(
  [System.Windows.Automation.TreeScope]::Descendants,
  [System.Windows.Automation.Condition]::TrueCondition) |
  ForEach-Object { $_.Current.Name } |
  Where-Object { $_ }
```

For screenshots on high-DPI displays, call
`SetProcessDpiAwarenessContext(-4)` before taking a screenshot; otherwise
`CopyFromScreen` returns a virtualized, cropped image.

## Release gate

Do not tag a release until:

- `scripts\build.ps1` completes with tests passing;
- portable mode is tested from a clean folder;
- the installer is tested without UAC;
- the read and stop shortcuts work in Notepad and a browser;
- no placeholder strings remain except the intentional personalization values;
- `SHA256SUMS.txt` matches the uploaded files.

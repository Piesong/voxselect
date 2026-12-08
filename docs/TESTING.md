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
- the language catalog and explicit code resolution;
- settings normalization/clamping, per-language profiles, voice-by-culture
  memory, and the third shortcut;
- corrupt settings quarantine and recovery;
- SSML escaping (injection), pitch formatting, and chunking;
- version comparison for the updater;
- detached RSA-SHA256 update-manifest verification;
- localization JSON parsing and key parity across all ten locale files.

Expected output ends with:

```text
Passed: 12; Failed: 0
```

## UI smoke test

`scripts\ui-smoke.ps1` launches the app and checks the main window, at least six
navigation items, buttons, a combo box, and the absence of raw `L.*` keys in the
accessibility tree:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\ui-smoke.ps1
```

It is a desktop test, not a headless CI test. Run it on a Windows 11 VM with a
normal interactive session. If VoxSelect is already running, attach to it instead
of launching a second instance:

```powershell
.\scripts\ui-smoke.ps1 -ProcessId (Get-Process VoxSelect).Id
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
| Next voice | Press Ctrl+Alt+L twice | Cycles installed languages; returns to the remembered voice |
| Shortcut capture | Click a shortcut field, press `Ctrl+Shift+R` | Field updates; no read occurs while capturing |
| Conflict | Assign an already-used system shortcut | Friendly error; previous shortcut remains active |
| Voice test | Click Test voice | Speech plays; no SAPI error in log |
| Pitch | Set pitch +6, test | Speech has higher pitch; no SSML error |
| Per-language | Select an English and a Chinese voice, set different rates | Values reload per voice language |
| Voice manager | Reading → Manage voices | Dialog lists installed SAPI voices; Speech/Language/Narrator buttons open the correct Settings pages; Refresh updates the list |
| No install catalogue | Open the Reading voice dropdown | Only installed SAPI voices; no "Install…" entries |
| Theme System | Choose Follow Windows, change Windows light/dark | VoxSelect follows the OS |
| Theme manual | Choose Light, then Dark | Theme changes immediately; changing Windows theme does not override the manual choice |
| Theme tray | Right-click tray → Theme → Light/Dark/Follow Windows | Same setting as General; checkmark follows the choice |
| Theme persisted | Restart after choosing Dark | Dark is restored |
| Idle memory | Start minimized, wait 45 seconds | Log shows memory trim; working set drops |
| Memory guard | Speak while hidden | No memory trim runs during speech |
| Window animation | Minimize/restore/close normally | Windows transitions are visible; close-to-tray fades |
| Store startup | Install MSIX, enable Start with Windows | Startup apps lists VoxSelect; reboot starts it |
| Installer startup | Enable Start with Windows in EXE build | HKCU Run entry exists; no startup copy needed |
| Narrator note | Open Manage voices | Explains that Narrator natural voices are not exposed to SAPI; no claim that VoxSelect can use/delete them |
| UI language | Switch all ten languages | All pages, tray, and status update immediately; no raw keys |
| English leak check | Switch to English, inspect every page | No Chinese text in labels, dates, or culture names |
| RTL | Switch to العربية | Layout mirrors; text remains readable; controls usable |
| Theme | Switch Windows app theme light/dark | UI updates; text remains readable |
| Close to tray | Enable, click close | Window hides; process remains; tray balloon |
| Exit on close | Disable, click close | Process exits |
| Startup | Enable Start with Windows | `HKCU\...\Run\VoxSelect` points to the exe with `--autostart` |
| Single instance | Launch a second copy while hidden | Second exits; first window appears |
| Updates | Click Check now with the real repo | Either up-to-date/available or a friendly rate-limit error; no crash |
| Privacy | Read a selection; inspect log/settings | No selected text present |
| Portable | Run from a folder with `portable.marker` | `data\settings.json` and `data\logs` created |
| Installer | Run setup in each language | No UAC prompt; per-user path; uninstall works |
| MSIX Store build | Pack with Partner Center identity | Unsigned package uploads to Partner Center; Microsoft signs |
| MSIX sideload | Pack and sign with a public cert | `Add-AppxPackage` succeeds; app launches |
| Crash log | Simulate an unhandled exception in a debug build | Crash report in log folder; dialog points to logs |

## TTS smoke test without speakers

A WAV probe was used during development to confirm that SAPI applies
`<prosody pitch="+50%">`. To repeat it, use `System.Speech` with
`SetOutputToWaveFile` in a small console project and compare the fundamental
frequency of the generated audio. This is a development check, not part of the
shipped test harness (audio output is machine-dependent).

## UI inspection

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
- the installer is tested without UAC in at least English and Chinese;
- the read, stop, and next-voice shortcuts work in Notepad and a browser;
- all ten UI languages have been opened once;
- the theme choices and voice manager are tested in the current OS language;
- no placeholder strings remain except intentional store/certificate values;
- `SHA256SUMS.txt` matches the uploaded files;
- the Store MSIX is unsigned, and the sideload MSIX (if published) is signed
  with a public certificate.

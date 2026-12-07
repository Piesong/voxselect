# Compatibility

## Supported systems

| System | Status | Notes |
|---|---|---|
| Windows 11 x64 | Primary | Developed and tested here. |
| Windows 11 ARM64 | Expected | .NET Framework 4.8 and SAPI are available on ARM64 Windows 11; the installer is architecture-neutral. Test before advertising. |
| Windows 10 22H2 x64 | Expected | .NET Framework 4.8 is included. Windows 10 is out of Microsoft support but VoxSelect continues to run. |
| Windows 10 1903–21H2 | Expected | Minimum supported OS. |
| Windows 8.1/7 | Not supported | .NET Framework 4.8 may be installable, but WPF/DPI/SAPI behavior and security updates are out of scope. |
| Microsoft Store MSIX | Expected | Store-signed package, x64; ARM64 packaging is a v1.2 item. |
| Sideload MSIX | Expected | Requires a trusted certificate; see [MSIX and Store](MSIX_AND_STORE.md). |
| Linux/macOS | Planned | Not implemented in v1.0. See the architecture roadmap. |

## Hardware

- Any x64/ARM64 CPU supported by Windows 11.
- An audio output device. If no output is available, VoxSelect still starts and
  shows a clear speech error instead of crashing.
- At least one SAPI voice. Windows ships voices in common languages; users can
  add more in Windows Settings.
- 100 MB free disk space is plenty; the app itself is under 1 MB.

## Display and accessibility

- Per-monitor DPI aware (PerMonitorV2 manifest).
- Light, dark, and high-contrast resource dictionaries.
- Keyboard navigation for the settings controls; shortcut fields are focusable.
- UI scales with Windows text scaling; extreme scaling may require scrolling.
- Custom window chrome supports resize, minimize, and close; maximize is
  available by double-clicking the title bar.
- Ten UI languages, including Arabic RTL. Font stacks are chosen per language:
  Microsoft YaHei UI for Chinese, Yu Gothic UI for Japanese, Tahoma/Segoe UI for
  Arabic, Segoe UI Variable for Latin.
- Long German/Czech strings can wrap; the settings pages scroll.

## Known environment limits

- **Elevated target apps**: Windows UIPI blocks synthetic Ctrl+C from a normal
  process. VoxSelect reports that no text was copied; it does not try to bypass
  the restriction.
- **Low-integrity sandboxes**: SAPI and clipboard/UIA access may be blocked by
  the sandbox. Run the app from a normal desktop folder.
- **No audio device**: speech fails gracefully and the log records the reason.
- **Clipboard formats**: if the clipboard contains a format that cannot be
  backed up safely, the fallback leaves the clipboard untouched and reports it.
- **Windows Voice availability**: voice quality and language coverage depend on
  the voices installed by the user/OEM. Use **Manage voices** to open Windows Settings; Windows decides whether a voice
  is downloadable/removable, and VoxSelect only lists installed SAPI voices.
- **MSIX portable marker**: `portable.marker` is not used by the MSIX; packaged
  builds always use AppData. The Store and sideload identities do not share
  settings.

## Forward compatibility

- The app uses documented Win32/UIA/SAPI APIs and no private COM interfaces.
- DWM attributes are applied optimistically and ignored if unsupported.
- The settings schema has a `SchemaVersion` field for future migrations.
- The installer is per-user and does not depend on machine-wide registry keys.

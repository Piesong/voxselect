# Changelog

All notable changes to VoxSelect are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[Semantic Versioning](https://semver.org/).

## [1.0.0] — 2026-12-06

### Added

- Fluent WPF settings window with General, Reading, Shortcuts, Updates, and
  About pages.
- Global read and stop shortcuts with click-to-capture fields and conflict
  handling.
- Windows SAPI voices, speed, pitch, volume, and per-language profiles.
- UI Automation selection reading with a guarded clipboard fallback that
  restores the previous clipboard.
- Notification-area icon and menu; close-to-tray or exit.
- Optional per-user startup (`HKCU`) with no administrator rights.
- Automatic light/dark/high-contrast themes and Fluent accent handling.
- English and Simplified Chinese UI.
- GitHub Releases update check, manual or automatic, without auto-execution.
- Portable mode with local `data` folder; per-user no-UAC installer.
- Rolling logs, crash reports, and diagnostics export with no reading content.
- Dependency-free test harness and release build scripts.

### Known limitations

- Installer and executable are unsigned by default.
- Reading elevated windows is not supported (Windows UIPI).
- The clipboard fallback cannot preserve every proprietary clipboard format and
  refuses to touch the clipboard when a safe backup is impossible.
- Linux and cloud/local-GPU voices are roadmap items, not part of 1.0.

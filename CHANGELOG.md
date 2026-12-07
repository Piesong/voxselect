# Changelog

All notable changes to VoxSelect are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[Semantic Versioning](https://semver.org/).

## [1.2.0] — 2026-12-07

### Added

- Manual **Follow Windows / Light / Dark** appearance in Settings and the tray
  menu. High contrast remains an automatic override.
- **Manage voices** dialog on the Reading page with links to Windows Speech,
  Language & region, and Narrator voice settings, plus a refresh action.
- Clear guidance that Narrator natural voices are not exposed through SAPI and
  that individual system voices cannot be removed by a normal app.
- Roadmap explanations for manual PDF/Electron validation and self-hosted
  Windows 11 desktop smoke tests.

### Changed

- The Reading dropdown now lists **only installed SAPI voices**. The “install”
  catalogue was removed; installation/removal is handled by Windows Settings.
- Settings schema version 3 adds `ThemeMode`.
- Store-only signing policy: no Authenticode certificate purchase for now.
- Deferred update asset download/verification; update checks remain
  informational and never execute an installer.

### Fixed

- Theme changes no longer overwrite a manual choice when Windows color settings
  change (high-contrast changes are still honored).
- Voice-manager and theme labels are localized in all ten UI languages.

## [1.1.0] — 2026-12-06

### Added

- Japanese, German, Spanish, French, Polish, Czech, Traditional Chinese, and
  Arabic UI translations, plus localized installer languages.
- A third global shortcut that cycles reading voices/languages; each language
  remembers its own voice and reading profile.
- Installable Microsoft voice entries in the Reading voice list. Selecting one
  opens the official Windows Speech settings; Windows performs the download.
- A Credits page with contributors, sponsors, and support links.
- “Read clipboard now” tray action for PDF/Electron apps that do not expose a
  selection.
- Signed update manifest support (`update-manifest.json` + detached RSA-SHA256
  `.sig`) with asset SHA-256 hashes; still no auto-download/execution.
- MSIX packaging pipeline for Microsoft Store submission and signed sideload
  builds.
- UIA document fallback for Chromium/Electron/PDF-style apps.
- Accessibility names for sliders, voice picker, and shortcut controls.
- UI smoke-test script and accessibility audit documentation.

### Fixed

- English UI no longer leaks Chinese culture names or localized dates.
- The tray menu now uses `L.Tray.*` keys and rebuilds in the selected language.
- Chinese text uses Microsoft YaHei UI and ClearType at high DPI.
- Installer wizard is no longer English-only.
- Startup settings validation now handles three distinct shortcuts.

### Changed

- Settings schema version 2 adds `NextVoiceHotkey` and per-culture
  `VoiceByCulture` memory.
- App version is derived from the assembly (csproj remains the source of truth).
- Installer minimum is Windows 10 1903 (build 18362) to match the documented
  system requirements.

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

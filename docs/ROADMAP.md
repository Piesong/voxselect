# Roadmap

The roadmap is directional, not a promise. Security and accessibility fixes take
priority over new features.

## v1.0 — Windows foundation (released)

- [x] WPF Fluent settings window with five pages
- [x] Global read/stop shortcuts with capture and conflict handling
- [x] Windows SAPI voices, speed, pitch, volume, per-language profiles
- [x] UIAutomation + guarded clipboard fallback
- [x] Tray menu, close-to-tray, per-user startup
- [x] Light/dark/high-contrast themes
- [x] English/Simplified Chinese UI
- [x] GitHub update check, no auto-execution
- [x] Portable ZIP and no-UAC per-user installer
- [x] Logs, crash reports, diagnostics export
- [x] Dependency-free test harness and release scripts

## v1.1 — Release hardening (current)

- [x] More UI languages: Traditional Chinese, Japanese, German, Spanish,
      French, Polish, Czech, Arabic (with RTL).
- [x] Localized tray menu, installer languages, and no English leaks in the
      English UI.
- [x] High-DPI Chinese font stack (Microsoft YaHei UI + ClearType).
- [x] Third global shortcut to switch reading voice/language; per-culture voice
      memory.
- [x] Microsoft voice discovery with an official Windows Settings install flow.
- [x] Credits page for contributors and sponsors.
- [x] “Read clipboard now” tray action.
- [x] UIA document fallback for Chromium/Electron/PDF-style apps.
- [x] Signed update manifest with SHA-256 asset hashes.
- [x] MSIX packaging and Microsoft Store submission workflow.
- [x] UI smoke-test script and accessibility audit documentation.
- [ ] Code-sign the EXE/installer with a public certificate (requires a
      certificate purchase; MSIX Store signing is separate).
- [ ] Full manual PDF/Electron validation across Acrobat, Edge, Chrome, VS Code.
- [ ] Automated UI smoke test on a Windows 11 VM in CI (desktop automation is
      not available on standard headless runners).

## v1.2 — Distribution and polish

- [ ] Signed sideload MSIX with a public certificate (not self-signed).
- [ ] MSIX `.msixbundle` for x64 + ARM64.
- [ ] Store `windows.startupTask` instead of the HKCU Run key inside MSIX.
- [ ] More languages: Portuguese, Italian, Korean, Russian, Turkish.
- [ ] Optional auto language detection (offline heuristic) in addition to the
      switch shortcut.
- [ ] Download + verify update asset, still user-initiated and never executed.
- [ ] Accessibility fixes from the Narrator audit.
- [ ] Automated desktop smoke test on a self-hosted Windows 11 runner.

## v2.0 — Cross-platform core

- [ ] Split `Core`/`ViewModels` into a platform-neutral library
- [ ] Avalonia Linux host with tray, shortcut portal, autostart `.desktop`
- [ ] Linux TTS backends: Piper, eSpeak-ng, speech-dispatcher
- [ ] Wayland/X11 selection providers
- [ ] Keep Windows SAPI backend as the reference implementation

## v2.x — Voice backends

- [ ] Azure Speech (key stored in Windows Credential Locker)
- [ ] AWS Polly
- [ ] OpenAI/other LLM TTS APIs
- [ ] Local GPU models (sovits, Piper, Kokoro) behind `ITtsService`
- [ ] Per-backend voice/profile selection in the same UI

## Non-goals

- Reading text from elevated windows by bypassing UIPI.
- Silent auto-download/execute of updates.
- Cloud-only accounts or telemetry.
- Bundling a browser engine for the UI.

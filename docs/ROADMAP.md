# Roadmap

The roadmap is directional, not a promise. Security and accessibility fixes take
priority over new features.

## v1.0 — Windows foundation (current)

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

## v1.1 — Release hardening

- [ ] Code-sign the executable and installer
- [ ] Signed update manifest with SHA-256 verification (still user-initiated)
- [ ] More UI languages (Japanese, German, Spanish, Traditional Chinese)
- [ ] Read-selected-text from browser PDF viewers and Electron apps: improve UIA
      coverage before falling back to the clipboard
- [ ] Optional “read clipboard now” action for apps with no selection
- [ ] Automated UI smoke test on a Windows 11 VM
- [ ] Accessibility audit (Narrator, keyboard-only flow, high contrast)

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

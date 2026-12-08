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

## v1.1 — Release hardening (released)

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
- [ ] Code-sign the EXE/installer with a public certificate (deferred; the
      Microsoft Store signs the Store MSIX).
- [ ] Full manual PDF/Electron validation across Acrobat, Edge, Chrome, VS Code.
- [ ] Automated UI smoke test on a Windows 11 VM in CI (desktop automation is
      not available on standard headless runners).

## v1.2 — Themes, voices, and Store polish (released)

- [x] Manual **Follow Windows / Light / Dark** appearance, in Settings and the
      tray menu.
- [x] Removed the “not installed” voice catalogue from the Reading dropdown.
- [x] **Manage voices** dialog with links to Windows Speech, Language & region,
      and Narrator settings; refresh installed voices.
- [x] Documented why Narrator natural voices are not exposed through SAPI, and
      why individual SAPI voices cannot be deleted without administrator rights.
- [x] Simplified voice removal path: Windows Settings owns install/remove.
- [x] Store-only signing policy documented (no Authenticode certificate
      purchase for now).
- [x] Deferred: download + verify update assets (the app still only checks
      GitHub Releases and opens the release page).

## v1.3 — Performance and packaged startup (current)

- [x] Idle memory trim after startup, on hide/minimize, and periodically.
- [x] Native DWM minimize/restore/close transitions for the custom chrome;
      fade when hiding to the tray.
- [x] Store/MSIX `windows.startupTask`; no HKCU Run in packaged builds.
- [x] Startup launcher copy for the autostart argument.
- [x] Repository migrated to `I:\deepseek-harness\windows_app_dev`; relative
      NuGet config and old-directory cleanup guide.

## v1.4 — Verification and distribution

- [ ] Full manual PDF/Electron validation across Acrobat, Edge, Chrome, VS Code.
      See [ROADMAP_EXPLAINED.md](ROADMAP_EXPLAINED.md#1-full-manual-pdfelectron-validation-across-acrobat-edge-chrome-vs-code).
- [ ] Automated UI smoke test on a self-hosted interactive Windows 11 runner.
      See [ROADMAP_EXPLAINED.md](ROADMAP_EXPLAINED.md#2-automated-ui-smoke-test-on-a-windows-11-vm-in-ci).
- [ ] Screenshot artifact and log upload from the desktop smoke workflow.
- [ ] MSIX `.msixbundle` for x64 + ARM64.
- [ ] More languages: Portuguese, Italian, Korean, Russian, Turkish.
- [ ] Optional auto language detection (offline heuristic) in addition to the
      switch shortcut.
- [ ] Accessibility fixes from a Narrator audit.

## Deferred / not planned for now

- **Download + verify update assets**: cancelled for the near term to keep the
  update path informational and the maintenance cost low. The app never
  auto-executes updates.
- **Authenticode code signing for EXE/installer**: deferred; Microsoft Store
  signs the Store MSIX. GitHub portable/EXE builds remain unsigned and show the
  normal SmartScreen warning.
- **Signed sideload MSIX with a public certificate**: deferred for the same
  cost reason; Store distribution is the signed channel.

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
- [ ] Optional OneCore backend for additional non-Narrator voices

## Non-goals

- Reading text from elevated windows by bypassing UIPI.
- Silent auto-download/execute of updates.
- Cloud-only accounts or telemetry.
- Bundling a browser engine for the UI.
- Deleting Windows system voices without the official Windows Settings flow.

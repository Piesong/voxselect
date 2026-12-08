# VoxSelect

**Select text anywhere. Press a shortcut. Listen.**

VoxSelect is a lightweight, open-source text-to-speech reader for Windows 10 and
Windows 11. It lives in the notification area, reads the current selection with
your configured global shortcut, and uses the voices already installed in
Windows. No telemetry, no account, no reading history.

[![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4)](https://www.microsoft.com/windows)
[![.NET Framework 4.8](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)](https://dotnet.microsoft.com/download/dotnet-framework)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![No telemetry](https://img.shields.io/badge/telemetry-none-success)](docs/PRIVACY.md)
[![MSIX ready](https://img.shields.io/badge/MSIX-Store%20%2B%20sideload-0078D4)](docs/MSIX_AND_STORE.md)

[简体中文](README.zh-CN.md)

![VoxSelect General settings](docs/assets/v11-general-en-1400.png)

<details>
<summary>More screenshots</summary>

| Reading | Shortcuts |
|---|---|
| ![Reading](docs/assets/v11-reading-1400.png) | ![Shortcuts](docs/assets/v11-shortcuts-1400.png) |

| Updates | Credits |
|---|---|
| ![Updates](docs/assets/v11-updates-1400.png) | ![Credits](docs/assets/v11-credits-1400.png) |

Arabic RTL: ![Arabic UI](docs/assets/v11-ar.png)

</details>

## What's new in 1.3

- **Lower idle memory**: automatic working-set trimming after startup, when
  minimized/hidden, and every ten minutes while idle. Speech and an active
  settings window are excluded; the tradeoff is documented in
  [Memory use](docs/MEMORY.md).
- **Native window transitions**: custom chrome no longer suppresses Windows
  minimize/restore/close transitions; close-to-tray uses a short fade.
- **Working Store startup**: packaged builds now use a `windows.startupTask`;
  the Store version no longer relies on `HKCU\Run` and appears in Task Manager →
  Startup apps after the user enables it.
- **Migration cleanup**: repository moved to
  `I:\deepseek-harness\windows_app_dev`; see
  [Migration notes](docs/MIGRATION_I_DRIVE.md).

## What's new in 1.2

- **Nine UI languages** plus Arabic RTL: English, Simplified and Traditional
  Chinese, Japanese, German, Spanish, French, Polish, Czech, and Arabic.
- **Localized installer** for the same language set.
- **Switch reading language** with a third global shortcut; each language
  remembers its own voice and reading profile.
- **Manage voices** from the Reading page: install language packs or remove
  voices in Windows Settings, refresh the installed SAPI list, and open Narrator
  voice settings. VoxSelect never installs or deletes system components.
- **Manual appearance**: Follow Windows, Light, or Dark, in Settings and the tray
  menu. High contrast still wins.

## What's new in 1.1

- **Read clipboard now** tray action for PDF/Electron apps that do not expose a
  selection.
- **Credits page** for code contributors and sponsors.
- **MSIX packaging** for Microsoft Store submission and signed sideload builds.
- **Signed update manifest** with SHA-256 asset hashes (still user-initiated and
  never auto-executed).
- **Better CJK typography** on high-DPI displays and a fully localized tray menu.

## Why VoxSelect?

Windows can read text with Narrator, but using it as a selection reader is
awkward. eSpeak-ng has no usable desktop GUI, and many closed-source readers
handle highly private clipboard data without clear privacy terms. VoxSelect is a
small native Windows app with a focused Fluent UI, an auditable codebase, and a
portable build that runs without installation or administrator rights.

## Features

- **Global read/stop shortcuts** with click-to-capture fields.
- **Language-switch shortcut** that cycles installed voice languages and restores
  each language's last voice.
- **Background memory trim** — idle/minimized working set is trimmed without
  touching speech or user data.
- **Native minimize/restore** — custom chrome keeps DWM transitions.
- **Packaged startup** — Store builds use a startup task, not HKCU Run.
- **Voice manager** — install/remove voices through the official Windows settings;
  only installed SAPI voices are listed. Narrator natural voices are not exposed
  to SAPI (see [the voice note](docs/NARRATOR_AND_VOICES.md)).
- **Windows SAPI voices** — choose any installed voice language and speaker.
- **Per-language reading profiles** — speed, pitch, and volume are saved
  separately for each culture.
- **UI Automation first**, with a guarded clipboard fallback that restores the
  previous clipboard. A "read clipboard now" action is available in the tray.
- **Native Fluent design** — Segoe UI Variable / Microsoft YaHei UI, rounded
  surfaces, manual light/dark or Follow Windows, high contrast, and Arabic RTL.
- **Notification-area control** — enable/disable, speak, read clipboard, switch
  voice, stop, settings, updates, about, donate, and exit.
- **Per-user startup** — optional `HKCU` Run entry, no administrator rights.
- **Close to tray or exit** — your choice.
- **Automatic or manual update checks** — GitHub Releases only; never
  auto-downloads or executes an update.
- **Signed update manifest** — optional RSA-SHA256 verification of asset hashes.
- **Local-first privacy** — no telemetry, no selected-text logging, no cloud
  speech by default.
- **Portable ZIP, no-UAC installer, and MSIX** distribution.

## Install

### Microsoft Store

The Store listing is built from an MSIX submission. Microsoft signs the package
during Store ingestion and delivers it to users. See
[MSIX and Store](docs/MSIX_AND_STORE.md) for the identity and submission flow.
Do not install the unsigned Store submission package directly.

### Portable ZIP (no installation, no UAC)

1. Download `VoxSelect-Portable-<version>.zip` from Releases.
2. Extract it to a folder you can write to (for example `Documents\VoxSelect`).
3. Run `VoxSelect.exe`; settings and logs stay in the `data` folder beside it.

The ZIP includes `portable.marker`. Keep that file next to the executable to keep
portable mode enabled.

### Per-user installer (no UAC)

1. Download `VoxSelect-Setup-<version>.exe` from Releases.
2. Run it. It installs to `%LOCALAPPDATA%\Programs\VoxSelect` and does not ask
   for administrator rights.
3. The installer creates a Start menu shortcut and an optional desktop shortcut.

> The current EXE installer is not code-signed. Until a public signing
> certificate is configured, SmartScreen may show an "unknown publisher"
> warning. Verify the SHA-256 checksum published with each release.
>
> The setup wizard is localized; the installed app uses the same language set.

### Sideload MSIX

A signed sideload MSIX can be attached to GitHub Releases. It uses a **separate
package identity** from the Store build and must be signed with a certificate
whose subject matches the manifest Publisher. See
[MSIX and Store](docs/MSIX_AND_STORE.md).

### Requirements

- Windows 10 version 1903 or later, or Windows 11 (x64 or ARM64).
- .NET Framework 4.8 (included with Windows 10 1903+ and Windows 11).
- At least one Windows speech voice. Install more in **Settings → Time &
  language → Speech**.
- Internet access is optional and used only for update checks and opening links.

## Use

1. Select text in any application.
2. Press **Ctrl+Alt+S** (default) to read it.
3. Press **Ctrl+Alt+X** (default) to stop.
4. Press **Ctrl+Alt+L** (default) to switch to the next reading language.
5. Change shortcuts, voice, speed, pitch, volume, interface language, startup,
   close behavior, and updates in the Settings window.
6. Right-click the VoxSelect icon in the notification area for quick actions,
   including **Read clipboard now**.

The app starts in the notification area when launched with Windows if **Start
minimized** is enabled. Closing the window keeps it running when **Close to the
notification area** is enabled.

## Languages

UI and installer: English, 简体中文, 繁體中文, 日本語, Deutsch, Español, Français,
Polski, Čeština, العربية.

The Reading voice picker lists every installed Windows SAPI voice. Microsoft
voices that are not installed appear as "Install …" entries; selecting one opens
Windows Settings, where Windows performs the download. VoxSelect never installs
system components silently.

## Privacy and security

- No telemetry, accounts, analytics, or reading history.
- Selected text is never written to disk or sent over the network.
- Clipboard fallback backs up and restores the clipboard; it can be disabled.
- Logs contain app events and errors, never selection or clipboard contents.
- The updater only checks GitHub Releases and opens the release page. It does
  not download or run an installer automatically.
- VoxSelect runs with normal user permissions and never asks for elevation.
- A signed update manifest can verify SHA-256 asset hashes; see
  [the manifest guide](docs/UPDATE_MANIFEST.md).

Read [the privacy policy](docs/PRIVACY.md) and [the security policy](SECURITY.md).

## Build from source

Prerequisites: Windows 10/11, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
and, only for the installer, [Inno Setup 6.7+](https://jrsoftware.org/isdl.php).

```powershell
# Check prerequisites
powershell -ExecutionPolicy Bypass -File .\scripts\bootstrap.ps1

# Build, run tests, produce portable ZIP + installer
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# Tests only
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# Optional MSIX: fill packaging/store-identity.json from Partner Center first
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Store -IdentityConfig .\packaging\store-identity.json

# Optional signed sideload MSIX (public code-signing certificate)
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Sideload -IdentityName "VoxSelect.Sideload" -Publisher "CN=<certificate subject>" `
  -CertificatePath .\codesign.pfx
```

Outputs land in `dist/`. The app targets .NET Framework 4.8 so it starts with no
bundled runtime and stays small (about 250 KB before packaging). See
[docs/BUILDING.md](docs/BUILDING.md), [docs/MSIX_AND_STORE.md](docs/MSIX_AND_STORE.md),
and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

The test harness is dependency-free:

```powershell
dotnet build VoxSelect.sln -c Release -m:1
tests\VoxSelect.Tests\bin\Release\net48\VoxSelect.Tests.exe
```

## Project documents

- [Architecture and extension points](docs/ARCHITECTURE.md)
- [Building and packaging](docs/BUILDING.md)
- [MSIX and Microsoft Store](docs/MSIX_AND_STORE.md)
- [Signed update manifest](docs/UPDATE_MANIFEST.md)
- [Testing](docs/TESTING.md)
- [UI smoke test](scripts/ui-smoke.ps1) and [accessibility audit](docs/ACCESSIBILITY.md)
- [Windows voices, Narrator, and removal](docs/NARRATOR_AND_VOICES.md)
- [Roadmap items explained](docs/ROADMAP_EXPLAINED.md)
- [Maintenance and dependency policy](docs/MAINTENANCE.md)
- [Compatibility](docs/COMPATIBILITY.md)
- [Roadmap](docs/ROADMAP.md)
- [Memory use and idle trimming](docs/MEMORY.md)
- [Packaged Store startup](docs/PACKAGED_STARTUP.md)
- [I: drive migration notes](docs/MIGRATION_I_DRIVE.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)
- [Contributors](CONTRIBUTORS.md) and [sponsors](SPONSORS.md)
- [AI agent / token-saving guide](AGENTS.md)
- [GitHub publishing guide (Chinese)](docs/GITHUB_UPLOAD_GUIDE.md)
- [Microsoft Store listing kit](store/README.md) (ten languages, screenshots, images)
- [VoxSelect 1.3 release and improvement guide (Chinese)](docs/V1.3_RELEASE_AND_IMPROVEMENT_GUIDE.md)
- [VoxSelect 1.2 release guide (historical)](docs/V1.2_RELEASE_AND_IMPROVEMENT_GUIDE.md)
- [VoxSelect 1.1 release guide (historical)](docs/V1.1_RELEASE_AND_IMPROVEMENT_GUIDE.md)

## Design goals

- **High cohesion, low coupling**: platform services sit behind small interfaces
  (`ITtsService`, `IStartupService`, `UpdateService`, `SelectionService`), while
  the view model contains presentation state and XAML contains styling.
- **Future Linux support**: speech/selection/platform boundaries are explicit. A
  future Avalonia or GTK host can reuse settings, profiles, SSML, and update
  logic without rewriting the UI.
- **Future cloud or local-GPU voices**: `ITtsService` is the seam for Azure,
  AWS, or a local model backend.
- **AI-friendly maintenance**: no generated code, no NuGet UI framework, a
  compact repo map, deterministic build, and one test harness.

## Contributing

Issues and pull requests are welcome. Please read
[CONTRIBUTING.md](CONTRIBUTING.md) and keep changes small, tested, and
privacy-preserving. The in-app Credits page is generated from
[`Credits.cs`](src/VoxSelect/Core/Credits.cs); add yourself to
[CONTRIBUTORS.md](CONTRIBUTORS.md) in the same pull request.

## Support VoxSelect

VoxSelect is free and MIT-licensed. If it saves you time, you can support its
development:

- **Ko-fi:** https://ko-fi.com/piesong
- **GitHub Sponsors:** https://github.com/sponsors/Piesong
- **Repository:** https://github.com/Piesong/voxselect

Sponsors are listed in [SPONSORS.md](SPONSORS.md) and on the in-app Credits page.

## License

MIT. See [LICENSE](LICENSE). VoxSelect is not affiliated with Microsoft.

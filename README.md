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

[简体中文](README.zh-CN.md)

![VoxSelect General settings](docs/assets/ui-general-en-1440.png)

<details>
<summary>More screenshots</summary>

| Reading | Shortcuts |
|---|---|
| ![Reading](docs/assets/ui-reading-1440.png) | ![Shortcuts](docs/assets/ui-shortcuts-1440.png) |

| Updates | About |
|---|---|
| ![Updates](docs/assets/ui-updates-1440.png) | ![About](docs/assets/ui-about-1440.png) |

Light theme: ![Light theme](docs/assets/ui-general-light-1400.png)

</details>

## Why VoxSelect?

Windows can read text with Narrator, but using it as a selection reader is
awkward. eSpeak-ng has no usable desktop GUI, and many closed-source readers
handle highly private clipboard data without clear privacy terms. VoxSelect is
a small native Windows app with a focused Fluent UI, an auditable codebase, and
a portable build that runs without installation or administrator rights.

## Features

- **Global read/stop shortcuts** with a click-to-capture shortcut field.
- **Windows SAPI voices** — choose the installed voice language and speaker.
- **Per-language reading profiles** — speed, pitch, and volume are saved
  separately for each voice language.
- **Clipboard-aware selection reading** — UI Automation first; optional
  clipboard fallback that restores your clipboard.
- **Native Fluent design** — Segoe UI Variable, rounded surfaces, light/dark
  theme following Windows, and high-contrast resources.
- **Notification-area control** — enable/disable reading, speak now, stop,
  settings, updates, about, donate, and exit.
- **Per-user startup** — optional `HKCU` Run entry, no administrator rights.
- **Close to tray or exit** — your choice.
- **Automatic or manual update checks** — GitHub Releases only; never
  auto-downloads or executes an update.
- **Local-first privacy** — no telemetry, no selected-text logging, no cloud
  speech by default.
- **Two release forms** — a no-UAC per-user installer and a portable ZIP.

## Install

### Portable (no installation, no UAC)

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

> The current build is not code-signed. Until a signing certificate is
> configured, Windows SmartScreen may show an "unknown publisher" warning. You
> can verify the SHA-256 checksum published with each release.
>
> The setup wizard is currently English-only; the installed application itself
> supports English and Simplified Chinese.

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
4. Change shortcuts, voice, speed, pitch, volume, interface language, startup,
   close behavior, and updates in the Settings window.
5. Right-click the VoxSelect icon in the notification area for quick actions.

The app starts in the notification area when launched with Windows if **Start
minimized** is enabled. Closing the window keeps it running when **Close to the
notification area** is enabled.

## Privacy and security

- No telemetry, accounts, analytics, or reading history.
- Selected text is never written to disk or sent over the network.
- Clipboard fallback backs up and restores the clipboard; it can be disabled.
- Logs contain app events and errors, never selection or clipboard contents.
- The updater only checks GitHub Releases and opens the release page. It does
  not download or run an installer automatically.
- VoxSelect runs with normal user permissions and never asks for elevation.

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
```

Outputs land in `dist/`. The app targets .NET Framework 4.8 so it starts with no
bundled runtime and stays small (about 250 KB before packaging). See
[docs/BUILDING.md](docs/BUILDING.md) for details and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
for the code map.

The test suite is a dependency-free console harness:

```powershell
dotnet build tests\VoxSelect.Tests\VoxSelect.Tests.csproj -c Release
tests\VoxSelect.Tests\bin\Release\net48\VoxSelect.Tests.exe
```

## Project documents

- [Architecture and extension points](docs/ARCHITECTURE.md)
- [Building and packaging](docs/BUILDING.md)
- [Testing](docs/TESTING.md)
- [Maintenance and dependency policy](docs/MAINTENANCE.md)
- [Compatibility](docs/COMPATIBILITY.md)
- [Roadmap](docs/ROADMAP.md)
- [Troubleshooting](docs/TROUBLESHOOTING.md)
- [Third-party notices](THIRD-PARTY-NOTICES.md)
- [AI agent / token-saving guide](AGENTS.md)
- [GitHub publishing guide (Chinese)](docs/GITHUB_UPLOAD_GUIDE.md)

## Design goals

- **High cohesion, low coupling**: platform services sit behind small interfaces
  (`ITtsService`, `IStartupService`, `UpdateService`, `SelectionService`), while
  the view model contains presentation state and the XAML contains styling.
- **Future Linux support**: the speech/selection/platform boundaries are explicit.
  A future Avalonia or GTK host can reuse the settings, profile, SSML, and update
  logic without rewriting the UI.
- **Future cloud or local-GPU voices**: `ITtsService` is the seam for Azure,
  AWS, or a local model backend.
- **AI-friendly maintenance**: no generated code, no NuGet UI framework, a
  compact repo map, deterministic build, and a single test harness.

## Contributing

Issues and pull requests are welcome. Please read
[CONTRIBUTING.md](CONTRIBUTING.md) and keep changes small, tested, and
privacy-preserving.

## Support VoxSelect

VoxSelect is free and MIT-licensed. If it saves you time, you can support its
development:

- **GitHub Sponsors:** https://github.com/sponsors/YOUR_GITHUB_USERNAME
- **Repository:** https://github.com/YOUR_GITHUB_USERNAME/voxselect

> Before publishing your fork, replace `YOUR_GITHUB_USERNAME` in `Branding.cs`,
> `README.md`, `README.zh-CN.md`, `docs/GITHUB_ABOUT.md`,
> `.github/ISSUE_TEMPLATE/config.yml`, and `installer/VoxSelect.iss`. See the
> [GitHub publishing guide](docs/GITHUB_UPLOAD_GUIDE.md).

## License

MIT. See [LICENSE](LICENSE). VoxSelect is not affiliated with Microsoft.

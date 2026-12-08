# AGENTS.md — VoxSelect maintenance map

This is the first file a new human or AI maintainer should read. It is intentionally
short. Read `docs/ARCHITECTURE.md` only for the area you are changing.

## What this is

A ~250 KB WPF app targeting **.NET Framework 4.8**. It reads the current text
selection with a global shortcut, using installed Windows SAPI voices. No runtime
NuGet packages. Portable and no-UAC per-user installer. Current release: **1.3**.

## Fast commands

```powershell
# Build + tests + portable zip + installer
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1

# Optional MSIX (unsigned Store submission, signed sideload)
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 -Mode Store `
  -IdentityName "StoreIdentity" -Publisher "CN=PartnerCenterPublisher"

# Tests only
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1

# Build app directly
dotnet build src\VoxSelect\VoxSelect.csproj -c Release

# Solution build; use -m:1 if parallel builds fail in a sandbox
dotnet build VoxSelect.sln -c Release -m:1
```

Local-only toolchain used during development (ignored by git):
`.\.tools\dotnet\dotnet.exe` and `.\.tools\NuGet.Config`.

## Map

| Need | File |
|---|---|
| App startup, service wiring, tray events, crash policy | `src/VoxSelect/App.xaml.cs` |
| Settings schema / per-language profiles | `Core/AppSettings.cs` |
| JSON persistence, corruption recovery | `Core/SettingsService.cs` |
| Shortcut parsing | `Core/HotkeyGesture.cs` |
| SSML escaping/chunking/pitch | `Core/SsmlBuilder.cs` |
| SAPI TTS | `Services/TtsService.cs` |
| Selection capture / clipboard backup | `Services/SelectionService.cs`, `ClipboardSnapshot.cs` |
| Hotkeys | `Services/HotkeyService.cs` |
| Tray menu | `Services/TrayService.cs` |
| Theme / localization | `Services/ThemeService.cs`, `LocalizationService.cs` |
| Theme choices | `Core/ThemeModes.cs` |
| Supported UI languages | `Core/LanguageCatalog.cs` |
| Voice manager / Settings links | `Views/VoiceManagerWindow.xaml`, `Services/ShellService.cs` |
| Narrator voice limitations | `docs/NARRATOR_AND_VOICES.md` |
| Memory trim | `Services/MemoryTrimService.cs`, `docs/MEMORY.md` |
| Packaged startup task | `Services/PackagedStartupService.cs`, `docs/PACKAGED_STARTUP.md` |
| Update check and signed manifest | `Services/UpdateService.cs`, `Core/ReleaseManifest.cs` |
| Contributors/sponsors data | `Core/Credits.cs` |
| Main state and commands | `ViewModels/MainViewModel.cs` |
| UI | `Views/*.xaml`, `Themes/Controls.xaml` |
| Strings | `Assets/Localization/*.json` (10 languages) |
| Tests | `tests/VoxSelect.Tests/Program.cs` |
| Installer | `installer/VoxSelect.iss`, `installer/languages/` |
| Release scripts | `scripts/build.ps1`, `scripts/create-release-manifest.ps1` |
| MSIX | `packaging/AppxManifest.template.xml`, `packaging/make-msix.ps1` |
| Store/signing docs | `docs/MSIX_AND_STORE.md`, `docs/UPDATE_MANIFEST.md` |

## Invariants — do not break

1. **Target `net48`; no `System.Range`/`Index` syntax, no APIs absent from .NET
   Framework 4.8, no third-party runtime package.**
2. **No UAC.** Manifest is `asInvoker`; installer is `PrivilegesRequired=lowest`
   and installs under `{localappdata}`. Unpackaged startup uses `HKCU`; packaged
   Store builds use the `windows.startupTask` manifest extension instead (MSIX
   ignores `HKCU\Run`).
3. **Never log or persist selected text or clipboard contents.** Log lengths and
   source (`UiAutomation`/`Clipboard`) only.
4. **Escape all speech text.** `SsmlBuilder` must remain the only place that
   builds speech markup. Never concatenate raw user text into XML.
5. **Clipboard fallback must restore the clipboard in `finally`.** If a full
   backup is impossible, do not touch it.
6. **Settings are untrusted.** `AppSettings.Normalize()` clamps/validates. Keep
   atomic save + `.bak` recovery.
7. **Every UI string exists in all ten locale files.** The test harness fails on
   any key mismatch across `Assets/Localization/*.json`. Do not add an English
   key without translating it, or explicitly accepting fallback for all locales.
8. **No auto-download/execute of updates.** The updater may only check the
   GitHub API and open a validated HTTPS release page.
9. **Only `RegisterHotKey`** for shortcuts. No low-level keyboard hook.
10. **Portable mode is triggered only by `portable.marker` or `--portable`.**
    Portable data lives in `data\`; installed data uses AppData.
11. **Never install or delete Windows speech voices/language packs from the
    app.** Windows Settings owns those actions; VoxSelect only opens the official
    pages and refreshes its installed-SAPI list.
12. **Do not claim Narrator natural voices are usable through SAPI.** They are
    not exposed by a supported API; see `docs/NARRATOR_AND_VOICES.md`.

## How to add a UI setting

1. Add the field to `AppSettings` and clamp it in `Normalize()`.
2. Add the property + save call to `MainViewModel`.
3. Add a `DynamicResource` string key to every locale file in
   `Assets/Localization/` (the test harness enforces parity).
4. Add the control to the relevant page; use existing `Card`, `SettingTitleStyle`,
   `SettingDescriptionStyle`, `ToggleSwitchStyle`, `FluentSliderStyle`.
5. Add a test if the value is parsed/clamped/persisted.
6. Build and smoke-test both themes.

## How to add a TTS backend

Implement `ITtsService` in `Services/`, select it in `App.xaml.cs`, and document
credential storage (DPAPI/Credential Locker only). Do not put cloud keys in
settings JSON. Keep the `ReadingProfile` contract (rate/pitch/volume per culture).

## Known local test quirks

- A low-integrity sandbox blocks SAPI and clipboard/UIA. Run the GUI from a
  normal medium-integrity desktop folder for speech tests.
- `CopyFromScreen` on a 200% DPI display captures a virtualized/cropped image.
  Call `SetProcessDpiAwarenessContext(-4)` in the capture process.
- Inno Setup 6.7+ may be installed per-user (`%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe`)
  or in a local development folder; the build script searches both standard locations.
  Do not hard-code a username or a machine-specific path.
- The repository `.tools/` and `dist/` folders are gitignored.

## Token-saving rules for AI agents

- Use `grep`/`glob` targeted at the map above; do not read the whole repo.
- Prefer editing an existing service/control over creating a new framework.
- Do not add comments that restate code; document decisions in `docs/`.
- Do not run `git diff` of generated/build files; they are ignored.
- Keep tests in the existing console harness; do not add a test framework.
- Update only the localization keys you add.
- Verify with `scripts/test.ps1` and the smallest relevant manual test.

## Personalization before publishing

The repository is already personalized for `Piesong/voxselect` and Ko-fi
(`https://ko-fi.com/piesong`). Preserve those values. If you fork or rebrand,
update `Branding.cs`, both READMEs, `docs/GITHUB_ABOUT.md`,
`.github/ISSUE_TEMPLATE/config.yml`, `installer/VoxSelect.iss`, the contribution
links, and the Store identity. See `docs/GITHUB_UPLOAD_GUIDE.md`.

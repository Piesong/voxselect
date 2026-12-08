# Architecture

## Stack decision

| Choice | Why |
|---|---|
| C# / .NET Framework 4.8 | Windows 10 1903+ and Windows 11 include the runtime. The app ships as a ~250 KB executable with no bundled runtime and starts quickly. |
| WPF | Mature native Windows UI, XAML styling, accessibility, per-monitor DPI, and no WebView or browser runtime. |
| System.Speech (SAPI 5) | Uses the voices the user already has, works offline, and needs no cloud account. |
| WinForms `NotifyIcon` | Small, stable notification-area integration; no extra tray framework. |
| No DI/container framework | The composition root is explicit and small, which keeps the app easy to audit and cheap for AI agents to modify. |

The app deliberately avoids third-party runtime packages. That keeps the attack
surface and license surface small and avoids a dependency becoming abandoned.

## Project layout

```text
src/VoxSelect/
  App.xaml, App.xaml.cs        Composition root, startup, tray wiring, crash handling
  Core/                        Platform-adjacent primitives and persisted models
    AppPaths.cs                Portable vs installed storage
    AppSettings.cs             Settings schema, validation, per-language profiles
    SettingsService.cs         Atomic JSON persistence, corrupt-file recovery
    HotkeyGesture.cs           Strict shortcut parsing/formatting
    SsmlBuilder.cs             Escaped SSML, chunking, pitch mapping
    VersionComparer.cs         Update version comparison
    LanguageCatalog.cs         Supported UI languages and culture metadata
    ThemeModes.cs              system/light/dark preference values
    Credits.cs                 Contributor/sponsor data for the Credits page
    ReleaseManifest.cs         Detached RSA-SHA256 update-manifest verifier
    LogService.cs              Rolling logs, crash reports
    NativeMethods.cs           Small user32/dwmapi P/Invoke surface
  Services/
    SapiTtsService.cs          ITtsService implementation backed by Windows SAPI
    SelectionService.cs        UI Automation first, guarded clipboard fallback
    ClipboardSnapshot.cs       Clipboard backup/restore
    HotkeyService.cs           RegisterHotKey message sink
    SingleInstanceService.cs   Named mutex + activation event
    TrayService.cs             NotifyIcon and context menu
    StartupService.cs          HKCU Run entry
    ThemeService.cs            Light/dark/high-contrast resources, accent, DWM chrome
    LocalizationService.cs     Embedded JSON -> WPF DynamicResource dictionaries
    UpdateService.cs           GitHub Releases API check + signed manifest assets
    DiagnosticsService.cs      Logs + environment archive
    ShellService.cs            HTTPS/folder/settings opening
  ViewModels/                  Presentation state and commands
  Views/                       SettingsWindow + six pages + VoiceManagerWindow
  Controls/                    HotkeyBox
  Themes/                      Colors and reusable Fluent styles
  Assets/                      Icon + ten localized string tables
tests/VoxSelect.Tests/         Dependency-free console test harness
installer/VoxSelect.iss        No-UAC per-user Inno Setup script + 10 languages
packaging/                     MSIX manifest, tile assets, MakeAppx/SignTool script
scripts/                       Bootstrap, build, test, signing, update manifest
```

## Runtime structure

```text
App (composition root)
 ├─ LogService
 ├─ SettingsService ── AppSettings (JSON)
 ├─ LocalizationService ── ResourceDictionary
 ├─ ThemeService ── ResourceDictionary + DWM
 ├─ SapiTtsService ── ITtsService
 ├─ SelectionService ── UIAutomation / ClipboardSnapshot
 ├─ HotkeyService ── RegisterHotKey message-only HwndSource
 ├─ SingleInstanceService ── Mutex + EventWaitHandle
 ├─ StartupService ── HKCU Run
 ├─ UpdateService ── GitHub API
 ├─ DiagnosticsService
 ├─ TrayService
 └─ MainViewModel ── SettingsWindow (6 pages)
```

The composition root is `App.xaml.cs`. The window has no service-locator and
does not construct platform services itself.

## Key flows

### Read the current selection

1. `WM_HOTKEY` arrives on the UI thread from `HotkeyService`.
2. `App` checks the master switch and calls `SelectionService`.
3. `SelectionService` tries `AutomationElement.FocusedElement` + `TextPattern`.
4. If no text is exposed and the fallback is enabled:
   - back up all clipboard formats that can be copied safely;
   - release the hotkey modifiers and send Ctrl+C;
   - wait for the clipboard sequence number to change;
   - read Unicode text;
   - restore the original clipboard in a `finally` block.
5. Text is sanitized, length-limited, and passed to `ITtsService`.
6. SAPI speaks escaped SSML chunks. Completion updates the status and tray state.

### Settings and per-language profiles

`AppSettings` is a plain JSON-serializable model. `Normalize()` clamps every
untrusted value. Profiles are keyed by voice culture (`en-US`, `zh-CN`, ...):

```json
{
  "SelectedVoice": "Microsoft David Desktop",
  "Profiles": {
    "en-US": { "Rate": 0, "Pitch": 6, "Volume": 100 },
    "zh-CN": { "Rate": -2, "Pitch": 0, "Volume": 90 }
  }
}
```

Changing the selected voice loads that culture's profile. Moving a slider updates
the active profile and schedules a debounced save. Saving is atomic (temp file,
`File.Replace`, `.bak`), and a corrupt file is quarantined and recovered from the
backup when possible.

### Appearance

`ThemeService` applies one of three user choices: `system`, `light`, or `dark`.
High contrast always overrides all three. In system mode it listens for Windows
personalization changes; in manual modes it ignores color/style changes but still
honors high-contrast changes. The Settings page and tray menu both write the same
`ThemeMode` setting, and the theme is applied before the main window is created.

### Voices and the voice manager

`SapiTtsService` lists only installed SAPI 5 voices. The Reading page no longer
shows a catalogue of missing voices. **Manage voices** opens
`VoiceManagerWindow`, which lists the installed voices and opens the official
Windows pages for Speech, Language & region, and Narrator. Windows owns install,
download, and removal; VoxSelect never silently installs or deletes system
components. Narrator natural voices are not exposed through SAPI; see
[NARRATOR_AND_VOICES.md](NARRATOR_AND_VOICES.md).

### Localization, fonts, and RTL

- Ten JSON tables are embedded as WPF resources. `LocalizationService` merges a
  `ResourceDictionary` with `L.*` keys; XAML uses `{DynamicResource L.Key}`.
  Language changes update the resource dictionary live.
- The language picker is a stable `LanguageOption` list; the system entry's label
  is updated in place, so `SelectedValue` is not reset when the language changes.
- `LanguageCatalog` is the single list of supported codes. `Resolve` maps system
  cultures (including `zh-Hant`) to a supported code.
- Font stacks are language-specific: Microsoft YaHei UI for Chinese, Yu Gothic UI
  for Japanese, Segoe UI/Tahoma for Arabic, and Segoe UI Variable for Latin.
  They are exposed as `AppFont`/`DisplayFont` dynamic resources with ClearType.
- Arabic sets `FlowDirection=RightToLeft` on the settings window and mirrors the
  tray menu; native-language names stay in the picker.
- `ThemeService` reads `AppsUseLightTheme` in system mode, merges
  `Light.xaml`/`Dark.xaml` (or `HighContrast.xaml`), and computes accessible
  accent brushes. It also sets DWM dark-titlebar and rounded corner attributes.
  `SystemEvents.UserPreferenceChanged` triggers a live update only when the user
  chose system mode, except high-contrast changes which always apply.
- High contrast falls back to `SystemColors` resources.

### Reading-language switch

`NextVoiceHotkey` is a third `RegisterHotKey` binding. `MainViewModel.NextVoice`
collects the distinct cultures of installed voices, chooses the next one, restores
`VoiceByCulture[culture]` when possible, and applies that culture's
`ReadingProfile`. It never installs a voice or changes the UI language.

### Voice management

`VoiceManagerWindow` lists only the installed SAPI voices. Its buttons open the
official Windows Speech, Language & region, and Narrator settings pages; Windows
owns the download, removal, and license. The app never injects, extracts, or
deletes voice files. Narrator natural voices are not exposed to SAPI; see
[NARRATOR_AND_VOICES.md](NARRATOR_AND_VOICES.md).

### Performance and window lifetime

`MemoryTrimService` runs only while speech is idle and the settings window is
hidden/minimized. It performs a full GC and `EmptyWorkingSet`, logs the before/
after working set and private bytes, and is throttled to avoid page-fault churn.
It is a mitigation for WPF/.NET baseline memory, not a native-memory rewrite; see
[MEMORY.md](MEMORY.md).

`SettingsWindow` uses custom `WindowChrome` with `WindowStyle=None`. Windows
disables DWM transitions for that style, so `ThemeService.ApplyWindowTheme`
explicitly enables `DWMWA_TRANSITIONS_FORCEDISABLED=0`. Minimize/maximize use
`SystemCommands`; close-to-tray uses a short opacity fade.

### Packaged startup

Unpackaged builds use `StartupService` (HKCU Run). Packaged Store builds cannot
use HKCU Run; they declare a `windows.startupTask` extension and launch
`VoxSelectStartup.exe`, a copy of the main executable that injects the autostart
argument. `PackagedStartupService` uses the WinRT `StartupTask` API. See
[PACKAGED_STARTUP.md](PACKAGED_STARTUP.md).

### Update check and signed manifest

`UpdateService` performs one HTTPS GET to the GitHub Releases API with a 12-second
timeout and a 256 KB response cap. It validates the release URL host/path and
only accepts stable releases. VoxSelect never downloads or executes an update;
the UI opens the release page in the default browser. The check can run manually
or at most once per 24 hours at startup.

When `Branding.UpdateManifestPublicKeyXml` is configured, the service also
downloads `update-manifest.json` and `update-manifest.sig` from the same release,
verifies the detached RSA-SHA256 signature over the exact manifest bytes, checks
the version, and exposes the asset SHA-256 dictionary. A missing/invalid manifest
does not block the ordinary release-page flow; it only marks the result
unverified. See [UPDATE_MANIFEST.md](UPDATE_MANIFEST.md).

### MSIX packaging

`packaging/make-msix.ps1` stages the built payload plus `packaging/Assets`, fills
`AppxManifest.template.xml`, and calls `MakeAppx`. `-Mode Store` leaves the
package unsigned for Partner Center ingestion; `-Mode Sideload` signs with a
provided PFX or a throwaway test certificate. The Store and sideload identities
are intentionally different. See [MSIX_AND_STORE.md](MSIX_AND_STORE.md).

### Shutdown and crash handling

- `ShutdownMode=OnExplicitShutdown`; closing to tray does not exit.
- `ExitApplication` sets a guard, saves settings, disposes hotkeys/tray/TTS/
  single-instance, closes the window, and calls `Shutdown()`.
- UI, AppDomain, and unobserved-task exceptions are logged. Crash reports are
  written to the log folder. A crash dialog points the user to the logs.

## Threading

- WPF requires STA; the UI thread owns windows, clipboard access, and WPF
  resources.
- UI Automation runs on a worker task so a slow target app does not freeze the
  settings window.
- SAPI completion events may arrive on a background thread; the app marshals
  state updates through `Dispatcher.BeginInvoke`.
- Logging is lock-protected; settings writes are serialized.

## Extension points

### A second Windows TTS backend

Implement `ITtsService`:

```csharp
public interface ITtsService : IDisposable
{
    event EventHandler<TtsStateChangedEventArgs>? StateChanged;
    bool IsSpeaking { get; }
    IReadOnlyList<VoiceOption> GetVoices();
    VoiceOption? SelectedVoice { get; }
    bool SelectVoice(string name);
    void Configure(ReadingProfile profile);
    bool Speak(string text);
    void Stop();
}
```

Cloud providers (Azure/AWS) or local models (sovits) can implement this without
touching the settings window. Credentials must use Windows DPAPI or Credential
Locker, not plain-text settings.

### Linux port

The intended split is:

- extract `Core/` and `ViewModels/` into a `netstandard2.0` or `net8.0` library;
- add an Avalonia/GTK host with a Linux tray, shortcut portal, and autostart
  `.desktop` file;
- replace `SapiTtsService` with Piper/eSpeak-ng/a cloud provider;
- replace UIAutomation with AT-SPI or X11 PRIMARY selection, respecting Wayland
  portal restrictions;
- keep `AppSettings`, `SsmlBuilder`, update, and profile code shared.

The current interfaces and folder boundaries are intentionally friendly to that
split. Do not put Windows-only P/Invoke in `Core/` models or view models.

### AI-agent maintenance rules

- Read `AGENTS.md` first; it contains the compact map and invariants.
- Prefer adding a small service + a test over touching `App.xaml.cs`.
- Add every user-visible string to **all ten** locale files; the test harness
  enforces exact key parity.
- Do not log selection text, clipboard text, or full settings contents.
- Do not add a runtime NuGet package without updating `THIRD-PARTY-NOTICES.md`
  and this document.
- Keep the UI framework-free: no WebView2, no Electron, no large control suites.
- Run `scripts/test.ps1` and a WPF smoke test after UI changes.
- Keep code comments for non-obvious security/threading decisions only; the
  architecture document carries the long explanations.

# Maintenance and long-term sustainability

VoxSelect intentionally depends on very little. This is the main defense against
a dependency being abandoned.

## Dependency policy

1. **No third-party runtime libraries by default.** The app uses .NET Framework,
   SAPI, UI Automation, WPF, and WinForms — all Windows components.
2. **Build-time tools are pinned and documented** (see
   `THIRD-PARTY-NOTICES.md`): .NET 8 SDK, Microsoft.NETFramework reference
   assemblies, optional Inno Setup, and optional Windows SDK BuildTools for
   MSIX.
3. A new dependency must be justified in a PR, be permissively licensed, and
   have an exit plan (what we do if it disappears).
4. Do not add a UI component suite, WebView2, Electron, Python runtime, or a
   large ORM/DI framework for a feature that can be written in a few files.

## Platform lifecycle

- .NET Framework 4.8 ships with Windows 10 1903+ and Windows 11. Microsoft
  supports it as a Windows component, but it no longer receives new language
  features.
- If Microsoft ends .NET Framework support, migrate the host to **.NET 8+
  self-contained** or an Avalonia/Linux-capable host. The `Core/` and
  `ViewModels/` boundaries make that a host migration, not a rewrite.
- Windows 10 reaches end of support in October 2025. VoxSelect still runs on it,
  but new releases should be tested on Windows 11 first.

## If a build tool disappears

| Tool | Fallback |
|---|---|
| .NET 8 SDK | Use a later SDK; `global.json` allows latestFeature. |
| Microsoft reference assemblies package | Install the .NET Framework 4.8 Developer Pack and set `TargetFrameworkRootPath`; or vendor the reference assemblies with license review. |
| Inno Setup | Generate the portable ZIP (still fully functional) and document a manual extraction/uninstall flow; or switch to WiX/MSIX after review. |
| GitHub Actions | The scripts work locally; use any Windows runner with .NET 8 + Inno Setup. |
| Windows SDK BuildTools | Install the full Windows SDK; MakeAppx/SignTool are only build-time tools. |
| A translation contributor disappears | The JSON tables are plain text; any maintainer or community member can update a locale. Keep English as the fallback and never block a release on a missing translation. |

## Security maintenance

- Watch GitHub Security Advisories for .NET, Inno Setup, and any future NuGet
  dependency.
- Re-run `scripts/test.ps1` and the manual matrix after a Windows cumulative
  update that changes SAPI or UIA.
- Keep the update check free of auto-execution. The signed manifest only verifies
  advertised asset hashes; it does not install or run anything.
- For Store releases, keep the uploaded MSIX unsigned (Microsoft signs on
  ingestion); for sideload releases, require a public certificate.
- Review the P/Invoke surface (`Core/NativeMethods.cs`) before each release.
- Refresh the “last reviewed” date in this file and `THIRD-PARTY-NOTICES.md`.

## Bus factor and handover

- `AGENTS.md` is the fast onboarding document for a new human or AI maintainer.
- The architecture document explains why the boundaries exist, not just where
  files live.
- The release process is scripted; no undocumented local machine state is
  required.
- The test harness and manual matrix are executable documentation.
- Keep the repository's Issues, Security advisories, and Releases pages as the
  source of truth.

## Versioning policy

- `MAJOR`: breaking settings/storage or platform changes.
- `MINOR`: new user-visible features, new backend, new language.
- `PATCH`: bug/security fixes, docs, translations without behavior changes.

Keep `CHANGELOG.md`, the csproj version, `Branding.Version`, and the installer
version in sync.

## Suggested yearly review

- Confirm the app still starts and speaks on a clean Windows 11 VM.
- Test Windows 10 22H2 if still supported by the maintainer.
- Verify the newest Inno Setup still compiles the script.
- Review GitHub Actions versions and pin updates.
- Re-read the privacy and security docs against the actual code.
- Refresh donation and repository links.
- Re-check the ten locale files and the installer language list.
- Verify the Store identity and the update-manifest public key are still current.

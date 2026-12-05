# Release checklist

## Before the build

- [ ] Replace `YOUR_GITHUB_USERNAME` everywhere:
      `rg "YOUR_GITHUB_USERNAME|YOUR_" -g '!dist/**' -g '!.tools/**'`
- [ ] Confirm the donation URL is real and opens correctly.
- [ ] Bump the version in:
  - [ ] `src/VoxSelect/VoxSelect.csproj`
  - [ ] `src/VoxSelect/Core/Branding.cs`
  - [ ] `installer/VoxSelect.iss` fallback
  - [ ] `CHANGELOG.md`
- [ ] Update screenshots if the UI changed.
- [ ] Review new dependencies and update `THIRD-PARTY-NOTICES.md`.
- [ ] Run `rg "TODO|FIXME"` and resolve release-blocking items.

## Build and test

- [ ] `powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1`
- [ ] Tests show `Passed: 10; Failed: 0`.
- [ ] Portable ZIP starts from a clean folder and creates `data\`.
- [ ] Installer runs without UAC, installs to `%LOCALAPPDATA%\Programs\VoxSelect`.
- [ ] Read and stop shortcuts work in Notepad and a browser.
- [ ] Voice test and nonzero pitch produce no SAPI error.
- [ ] Language switch and light/dark theme are correct.
- [ ] Close-to-tray, exit-on-close, startup toggle, and second-instance activation work.
- [ ] Uninstaller removes the app; user settings remain by design.
- [ ] `SHA256SUMS.txt` matches the built assets.

## Sign (recommended)

- [ ] Sign `VoxSelect.exe` before compiling the installer.
- [ ] Sign the installer.
- [ ] Verify signatures with `signtool verify /pa /v`.
- [ ] Upload `SHA256SUMS.txt`.

## Publish

- [ ] Create tag `v<version>`.
- [ ] Upload:
  - [ ] `VoxSelect-Setup-<version>.exe`
  - [ ] `VoxSelect-Portable-<version>.zip`
  - [ ] `SHA256SUMS.txt`
- [ ] Write release notes from `CHANGELOG.md`.
- [ ] Verify the download links from a logged-out browser.
- [ ] Check the repository About text, topics, and donation link.
- [ ] Announce with the privacy and no-UAC points.

## After publishing

- [ ] Download the release assets and run them once.
- [ ] Check GitHub Security advisories and issues.
- [ ] Monitor SmartScreen/defender feedback.
- [ ] Update the roadmap and close the milestone.

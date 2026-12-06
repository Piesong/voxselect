# Security policy

## Supported versions

Security fixes are provided for the latest release. Older releases may receive
a fix when the issue is trivial and low risk.

## Reporting a vulnerability

Please **do not open a public issue** for a vulnerability. Use GitHub's private
vulnerability reporting:

1. Open the repository's **Security** tab.
2. Choose **Report a vulnerability**.
3. Include the VoxSelect version, Windows version, reproduction steps, and a
   minimal proof of concept.

If private reporting is unavailable, contact the maintainer listed in the
repository profile. Please allow a reasonable disclosure window before
publishing details.

## Security model

VoxSelect runs as the current user with the `asInvoker` manifest. It never asks
for administrator rights, installs a service, or creates a scheduled task.

### Assets

- The user's selected text and clipboard contents (highly sensitive).
- The user's settings, voice choice, and reading history (the app deliberately
  stores no reading history).
- The integrity of the update path and release artifacts.

### Trust boundaries and attack surface

| Boundary | Risk | Controls |
|---|---|---|
| Global hotkeys | A malicious app could try to trigger reading | Only `RegisterHotKey` is used; no low-level keyboard hook. Shortcuts are limited to three user-selected combinations. |
| Selected text | Clipboard leakage or command injection | UI Automation is preferred. Clipboard fallback backs up formats before Ctrl+C and restores them. Text is never logged, saved, or sent. |
| SSML / TTS | XML injection into the speech engine | Text is XML-escaped and length-limited. Only a fixed `<prosody>` wrapper is generated. |
| Settings file | Hand-edited or corrupted JSON | Parsed with a strict serializer, validated and clamped, quarantined on failure, and recovered from a backup when possible. |
| Update check | Malicious or spoofed release URL | HTTPS only; GitHub Releases API; release URL host and path are validated; updates are never downloaded or executed automatically. An optional detached RSA-SHA256 manifest verifies asset hashes. |
| Links | Opening arbitrary protocols | Only HTTPS links are opened through the shell. |
| Logs / diagnostics | Sensitive content in logs | Selection and clipboard contents are never passed to the logger. Diagnostics include logs and settings only. |
| Elevation | UIPI blocks input to elevated windows | The app does not attempt to bypass UIPI. Users see a clear failure instead. |

### Explicit non-goals

- Reading selections from elevated windows. This requires synthetic input that
  Windows deliberately blocks, and bypassing UIPI would be unsafe.
- Protecting against a compromised local administrator or malware running as
  the same user. No user-mode application can do that reliably.
- Protecting clipboard contents from clipboard managers or other software that
  already observes the clipboard. The fallback is best-effort and can be
  disabled in Settings.

## Hardening recommendations for releases

- Sign `VoxSelect.exe` and the installer with an Authenticode certificate.
- Publish SHA-256 checksums with every release (the build script does this).
- Use an unsigned MSIX for Store submission (Microsoft signs it), and a
  separately signed MSIX for sideloading. Do not reuse the Store identity for a
  self-signed package.
- Configure `Branding.UpdateManifestPublicKeyXml` and publish
  `update-manifest.json` + `.sig`; rotate keys with a new app release.
- Enable GitHub private vulnerability reporting and branch protection.
- Review the dependency and GitHub Actions diff before each release.
- Never add an auto-executing updater without signature verification.

## Known limitations

- The installer and executable are not signed by default. Until a public
  certificate is configured, Windows SmartScreen may show a warning. A Store
  MSIX is signed by Microsoft; a GitHub sideload MSIX needs its own public cert.
- Clipboard fallback cannot preserve every proprietary clipboard format. When a
  full backup is not possible, VoxSelect leaves the clipboard untouched.
- Logging is best-effort if the disk is full or the log folder is read-only.

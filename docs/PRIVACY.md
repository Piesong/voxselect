# Privacy

VoxSelect is a local desktop utility. It has no account system, telemetry,
analytics, advertising, or cloud speech service.

## What is stored

Installed build:

- `%APPDATA%\VoxSelect\settings.json` — voice choice, per-culture voice memory,
  three hotkeys, UI language, per-language speed/pitch/volume profiles, update
  preference, and last update check time.
- `%LOCALAPPDATA%\VoxSelect\logs\` — rolling application event and error logs.

Portable build (`portable.marker` next to the executable):

- `data\settings.json`
- `data\logs\`

Logs contain app events, error codes, exception stack traces, and environment
versions. They **do not** contain selected text, clipboard contents, or reading
history.

## Clipboard

Windows UI Automation is used first. If the active control does not expose a
selection, the optional clipboard fallback:

1. backs up the current clipboard formats in memory;
2. sends Ctrl+C to the active app;
3. reads the copied selection;
4. restores the previous clipboard contents.

The selected text is held in memory only for the current reading and is never
written to disk or sent over the network. The fallback can be turned off in
Settings → Reading. If the clipboard cannot be backed up safely, VoxSelect does
not modify it.

## Network access

VoxSelect makes a network request only when checking for updates and only if the
maintainer has configured the GitHub repository:

- HTTPS `GET https://api.github.com/repos/<owner>/<repo>/releases/latest`
- A User-Agent identifying VoxSelect and its version.

If a signed update manifest is configured, the app may also fetch
`update-manifest.json` and `update-manifest.sig` from the same release. These
requests contain no reading content or personal data; they are only used to
verify SHA-256 asset hashes. Clicking the donation or GitHub buttons opens the
default browser; that site's privacy policy applies.

## Microsoft voices

Choosing **Manage voices** opens the official Windows Speech/Language settings.
Windows performs the download, removal, and licensing. VoxSelect does not
download, extract, inject, or delete voice files, and does not know when Windows
finishes; click **Refresh list** after installing or removing a voice.

## Microsoft Store

If you install from the Microsoft Store, Microsoft may collect Store-related
telemetry under its own privacy statement. VoxSelect itself still has no
telemetry and no reading history.

## Deleting your data

- Installed: delete `%APPDATA%\VoxSelect` and `%LOCALAPPDATA%\VoxSelect`.
- Portable: delete the `data` folder next to the executable.

Uninstalling the app leaves settings in place so a reinstall keeps your
preferences. Delete the folders above to remove them.

## Children

VoxSelect is a general-purpose desktop utility and does not collect personal
information from anyone, including children.

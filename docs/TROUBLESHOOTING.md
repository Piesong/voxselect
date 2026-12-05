# Troubleshooting

## Nothing is spoken

1. Open **Settings → Reading** and click **Test voice**.
2. If there is no sound, check the Windows volume mixer and the default output
   device.
3. Confirm at least one voice appears in the voice list. Windows voices are in
   **Settings → Time & language → Speech**.
4. Check the log folder from **About → Diagnostics → Open logs folder** for
   `SAPI reported a speech error` or `No usable default audio output`.

## The read shortcut does nothing

- Confirm the master switch is on.
- Try pressing the shortcut while Notepad has focus.
- If the shortcut field shows an error, another app may own the combination.
  Pick a different one.
- Elevated apps cannot be read because Windows blocks synthetic input to them.
- Check the log for `Read shortcut pressed.` If it is absent, Windows did not
  deliver `WM_HOTKEY`; change the shortcut.
- Some keyboard software intercepts shortcuts before Windows. Test with another
  combination.

## No selected text is found

- Some controls expose selection through UI Automation; others require the
  clipboard fallback. Enable **Clipboard fallback** in Settings.
- If the clipboard contains data VoxSelect cannot back up safely, it refuses to
  overwrite it. Copy the text manually and use a clipboard reader, or select it
  in an app that supports UIA.
- Protected/elevated windows are not supported by design.

## The shortcut field keeps capturing

Press **Esc** or click elsewhere to cancel. The app temporarily unregisters the
global shortcuts while capturing so the new combination is not triggered.

## The app closes instead of minimizing to the tray

Disable **Close to the notification area** if you want the close button to quit.
To reopen a hidden window, double-click the tray icon or launch VoxSelect again.

## The tray icon is missing

Windows 11 hides new icons in the overflow chevron. Open the chevron and drag
VoxSelect onto the taskbar if desired. If the icon is absent entirely, check the
log for a tray initialization error and restart the app.

## “Updates are not configured”

The repository owner/repo in `Branding.cs` is still a placeholder. This is
expected for an unpublished fork. Replace it and rebuild; see
`docs/GITHUB_UPLOAD_GUIDE.md`.

## SmartScreen warning

The release is not signed yet. Verify the SHA-256 checksum from the release
page, or build from source. The project recommends code signing before a wide
release.

## Reset settings

- Installed: close VoxSelect, rename or delete `%APPDATA%\VoxSelect\settings.json`.
- Portable: rename or delete `data\settings.json` next to the executable.
- If the file is corrupt, the app quarantines it as
  `settings.json.corrupt-<timestamp>` and may recover `settings.json.bak`.

## Collect diagnostics

**Settings → About → Diagnostics → Export diagnostics** creates a ZIP with logs
and environment details. It does not include selected text or clipboard content.
Attach it to a GitHub issue after reviewing it.

## Logs are empty

Check that the log folder is writable. The app disables logging silently if the
disk/folder is read-only so that logging cannot crash the app.

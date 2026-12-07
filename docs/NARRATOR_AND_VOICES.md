# Windows voices, Narrator natural voices, and removal

VoxSelect uses **SAPI 5** through `System.Speech`. That is the same installed
voice set exposed to classic Windows desktop apps. Windows has other voice
systems, and they are not interchangeable.

## What VoxSelect can use

- Installed **SAPI 5 desktop voices** under:
  `HKLM\SOFTWARE\Microsoft\Speech\Voices\Tokens`
- These are the voices shown in the Reading page.
- VoxSelect enumerates only installed, enabled voices. It does **not** show a
  catalogue of voices that are not installed.

Typical desktop voices: Microsoft David, Zira, Huihui, Haruka, etc. The exact
list depends on the Windows language packs and voices the user installed.

## Can VoxSelect use Narrator's natural voices?

**Not through a supported Windows API.**

Narrator's downloaded natural voices are embedded Azure neural voices used by
Narrator through Microsoft's private/embedded speech stack. They are not
published as SAPI 5 voices and are not exposed to third-party desktop apps by a
documented API. Windows 11's Narrator settings page can install and remove them
for Narrator only.

The `Windows.Media.SpeechSynthesis` API exposes some **OneCore** voices, but it
does not expose Narrator's natural voices, and replacing the app's SAPI backend
would not give access to them.

### Unsupported workarounds (not included)

- Copying `Speech_OneCore` registry tokens into `Speech` can make some OneCore
  voices visible to SAPI, but it is unsupported, may require administrator
  rights, and can break voice selection or Windows components. VoxSelect does
  not do this.
- Third-party adapters such as **NaturalVoiceSAPIAdapter** can bridge Narrator
  natural voices into SAPI. They are separate projects with their own security,
  licensing, and support implications. VoxSelect does not bundle, install, or
  endorse one. If the user installs such an adapter, the bridged voices may
  appear in the normal SAPI list after **Refresh list**.

### What VoxSelect does instead

- **Manage voices** on the Reading page opens this dialog:
  - **Open Speech settings** — official Windows speech voice management.
  - **Open Language & region** — install/remove language packs, which can add or
    remove SAPI voices.
  - **Open Narrator settings** — download/remove Narrator natural voices for
    Narrator itself.
- The dialog explains clearly that Narrator natural voices cannot be used by
  VoxSelect, rather than showing inaccessible voices in the dropdown.

## Why VoxSelect does not delete a voice directly

SAPI voices are per-machine Windows components, usually installed by a language
pack or an OEM. A normal user-mode app cannot remove an individual SAPI voice
without elevation, and deleting registry tokens/files by hand is unsafe.
VoxSelect therefore:

- never elevates;
- never silently installs or removes system components;
- directs the user to the official Windows Settings pages, where Windows owns
  the operation and its confirmation/security model.

To remove a voice:

1. Open **Settings → Time & language → Language & region**.
2. Remove the language pack or speech pack that installed the voice (this can
   remove the associated SAPI voice).
3. Or open **Settings → Accessibility → Narrator** to remove Narrator natural
   voices; those are separate from SAPI and were never visible to VoxSelect.
4. Return to **Manage voices → Refresh list**.

## Future options

- A native **OneCore** backend (`Windows.Media.SpeechSynthesis`) could expose
  additional non-Narrator OneCore voices, but would require a WinRT interop
  layer and careful packaging. It is not in v1.2.
- A supported Narrator natural-voice API would require Microsoft to publish one;
  none exists today.
- Cloud neural TTS backends (Azure Speech, etc.) are the supported route to
  higher-quality voices; they would be opt-in, key-stored-in-Credential-Locker
  backends, not a replacement for the local default.

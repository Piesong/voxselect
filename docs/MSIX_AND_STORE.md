# MSIX, Microsoft Store, and signing

VoxSelect is a full-trust WPF desktop app. It can be distributed as:

1. **Microsoft Store MSIX** — the recommended signed, UAC-free channel.
2. **Sideload MSIX** — signed with your own code-signing certificate for a
   GitHub release.
3. **Portable ZIP / per-user EXE installer** — existing channels.

The three channels have different identity and signing rules. Do not mix them.

## Important: what Microsoft Store signs

Partner Center **signs the package during Store ingestion**. You upload an
**unsigned** MSIX (and may upload a bundle) and Microsoft signs the approved
package before delivery. Do not sign the Store package with a local certificate:
its Publisher DN would not match the Partner Center identity and the submission
would be rejected.

There is no supported Partner Center step that gives you a Store-signed MSIX to
re-upload to GitHub as a general installer. The Store-signed package is delivered
by the Store and is governed by the Microsoft Store terms. If you want a signed
package on GitHub, build and sign a **separate sideload MSIX** with your own
certificate, or publish the signed EXE/installer.

Recommended split:

| Channel | Identity | Signature |
|---|---|---|
| Microsoft Store | Partner Center identity, e.g. `VoxSelect` | Microsoft Store signs on ingestion |
| GitHub sideload | `VoxSelect.Sideload` | Your Authenticode/MSIX code-signing cert |
| GitHub portable/EXE | none (Win32) | Optional Authenticode signing |

Using the same identity for Store and sideload makes the two installations fight
over the same package family; use distinct identities.

## Store submission

### 1. Reserve the product

In [Partner Center](https://partner.microsoft.com/):

1. Create a **Windows app** product.
2. Reserve the product name.
3. Open **Product management → Product identity**.
4. Copy **Package/Identity/Name**, **Publisher**, and **Publisher display name**.

The Publisher value is the full DN, for example:

```text
CN=12345678-1234-1234-1234-123456789012
```

### 2. Build an unsigned Store package

First build the payload:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -NoInstaller
```

Then build the Store MSIX with the real identity and publisher:

```powershell
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Store `
  -IdentityName "123456YourStoreIdentity" `
  -Publisher "CN=12345678-1234-1234-1234-123456789012" `
  -PublisherDisplayName "Piesong" `
  -Version "1.1.0"
```

Output:

```text
dist\VoxSelect-1.1.0-x64-store.msix
```

This file is intentionally unsigned. Do not install it directly on a normal
machine; Windows will reject it. It is for Store ingestion.

### 3. Submit

1. Partner Center → your app → **Packages**.
2. Upload the unsigned `.msix`.
3. Complete the Store listing:
   - description, screenshots, tile assets;
   - privacy policy URL (use `docs/PRIVACY.md` on GitHub);
   - age rating;
   - pricing (free);
   - capabilities explanation for `runFullTrust`.
4. Submit for certification.
5. Run the Windows App Certification Kit (WACK) if Partner Center requests it.

Microsoft signs the package after certification. Store users get automatic
updates through the Store.

## GitHub sideload MSIX

Windows installs only signed MSIX packages. For a public GitHub release you need
a certificate whose **subject exactly matches the manifest Publisher**.

### Option A — self-signed (local testing only)

```powershell
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Sideload `
  -SelfSign `
  -Version "1.1.0"
```

This creates:

```text
dist\VoxSelect-1.1.0-x64-sideload.msix
dist\VoxSelect-dev-test.pfx
dist\VoxSelect-dev-test.cer
```

Trust the `.cer` in **Trusted People** on the test machine, then:

```powershell
Add-AppxPackage .\dist\VoxSelect-1.1.0-x64-sideload.msix
```

**Never publish the self-signed PFX or use it for a public download.** Windows
warns users and the identity is not trustworthy.

### Option B — public code-signing certificate (recommended for GitHub)

Buy an Authenticode/EV code-signing certificate whose subject is a stable
publisher name, for example:

```text
CN=VoxSelect
```

Export it as a password-protected PFX and sign:

```powershell
powershell -ExecutionPolicy Bypass -File .\packaging\make-msix.ps1 `
  -Mode Sideload `
  -IdentityName "VoxSelect.Sideload" `
  -Publisher "CN=VoxSelect" `
  -CertificatePath .\codesign.pfx `
  -CertificatePassword (Read-Host -AsSecureString "PFX password") `
  -Version "1.1.0"
```

The resulting `.msix` can be attached to GitHub Releases. Users still need the
certificate chain to be trusted; a publicly trusted Authenticode certificate is
required for a warning-free install. An enterprise/self-signed chain requires
installing the `.cer` first.

> **SignTool tip:** `signtool.exe` and `makeappx.exe` should come from the same
> Windows SDK installation, and the SDK's `AppxSip.dll`/`appxsigning` components
> must be present. If `signtool` reports “This file format cannot be signed
> because it is not recognized”, use the **MSIX Packaging Tool** or Visual
> Studio's *Publish → Create App Packages* signing step instead. The Store
> submission path does not require local MSIX signing.

## Architecture and package assets

The manifest template is `packaging/AppxManifest.template.xml`; tile/splash
assets are in `packaging/Assets/`. The package contains:

```text
VoxSelect.exe
VoxSelect.exe.config
README.md
LICENSE
THIRD-PARTY-NOTICES.md
AppxManifest.xml
Assets\...
```

The MSIX uses the `runFullTrust` restricted capability because the app is a
desktop WPF program that reads the selection via UI Automation and SAPI.

## Known MSIX differences

- **Startup**: the current app uses a per-user `HKCU\...\Run` entry. This is not
  the cleanest Store pattern; a future version should use a packaged
  `windows.startupTask` extension. Do not enable startup in a Store submission
  without checking current Store policy.
- **Portable mode**: `portable.marker` is not used in the installed MSIX; data
  goes to AppData.
- **Settings location**: Store and sideload packages have different package
  identities, so they do not share settings.
- **Updates**: Store builds update through the Store. Sideload MSIX and portable
  builds update manually through GitHub Releases.
- **x64/ARM64**: the current build produces an x64 package. For ARM64, run the
  script with `-Architecture arm64`; for a universal download, build both and
  create a `.msixbundle`. The app itself is AnyCPU.
- **Single instance**: the named mutex is per process/user; a Store and sideload
  copy with different identities can both run. Use one channel at a time.

## WACK and Store checklist

- [ ] App launches and exits without errors.
- [ ] No unsupported API calls or blocked file access.
- [ ] `runFullTrust` capability is documented in the listing.
- [ ] Privacy policy URL is public and points to `docs/PRIVACY.md`.
- [ ] The product identity and Publisher exactly match Partner Center.
- [ ] The Store package is **unsigned** when uploaded.
- [ ] Screenshots show all major pages and both themes.
- [ ] The app does not require admin rights.
- [ ] No auto-download/execute of updates.
- [ ] Age rating and category (Productivity/Utilities) completed.

## References

- [Sign your MSIX package](https://learn.microsoft.com/windows/msix/package/sign-msix-package-guide)
- [Package a desktop app](https://learn.microsoft.com/windows/apps/desktop/)
- [Microsoft Store publishing](https://learn.microsoft.com/windows/apps/publish/)


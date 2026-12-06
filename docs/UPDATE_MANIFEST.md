# Signed update manifest

VoxSelect can attach a detached RSA-SHA256 signature to a release manifest. This
lets the app verify that the release asset hashes it displays came from the
maintainer, without downloading or executing an installer.

The update flow remains **informational**:

1. App calls the GitHub Releases API.
2. If a newer stable release exists, it downloads `update-manifest.json` and
   `update-manifest.sig` from the release assets.
3. It verifies the signature with the public key embedded in
   `Branding.UpdateManifestPublicKeyXml`.
4. It validates the release version and displays the asset SHA-256 hashes.
5. The user opens the GitHub release page manually.

The app never downloads or runs the update automatically.

## 1. Generate a key pair

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\generate-update-key.ps1
```

Outputs:

```text
dist\update-keys\voxselect-update-private.xml
dist\update-keys\voxselect-update-public.xml
```

Store the **private** XML offline or in a GitHub Actions secret. Never commit it.
The `.gitignore` excludes `*private*.xml`.

## 2. Embed the public key

Copy the whole public XML into `Branding.UpdateManifestPublicKeyXml`:

```csharp
public const string UpdateManifestPublicKeyXml =
    "<RSAKeyValue><Modulus>...</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
```

Rebuild. Until this value is set, the app ignores the manifest and keeps the
normal GitHub release check.

## 3. Build and sign a release

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 `
  -UpdatePrivateKeyPath .\dist\update-keys\voxselect-update-private.xml
```

The build produces:

```text
update-manifest.json
update-manifest.sig
```

The manifest contains:

```json
{
  "version": "1.1.0",
  "channel": "stable",
  "publishedAt": "2026-12-06T...",
  "assets": {
    "VoxSelect-Portable-1.1.0.zip": "sha256...",
    "VoxSelect-Setup-1.1.0.exe": "sha256..."
  }
}
```

The `.sig` file is a base64 RSA-SHA256 signature over the **exact manifest
bytes**. Upload both files to the GitHub release along with the binaries.

## 4. Verify manually

```powershell
Get-Content dist\update-manifest.json -Raw
Get-Content dist\update-manifest.sig
Get-FileHash dist\VoxSelect-Setup-1.1.0.exe -Algorithm SHA256
```

Compare the asset hash with the manifest and `SHA256SUMS.txt`.

## 5. Release workflow

The GitHub Actions release workflow uploads `update-manifest.json` and
`update-manifest.sig` when present. To sign in CI, add a repository secret:

```text
VOXSELECT_UPDATE_PRIVATE_KEY_XML
```

and pass the secret to `build.ps1` as an environment/file input. Do not put the
private key in the repository or a workflow log.

## Threat model

- The manifest is served from the same GitHub release as the binaries. TLS and
  the GitHub account protect transport; the RSA signature protects against a
  tampered manifest/asset hash list.
- The signature does not prove that the binary was not replaced before upload.
  Code signing (Authenticode/MSIX) and release review remain necessary.
- The app still opens the release page; the user must verify the source and
  choose to install.
- Rotating keys requires a new app release with the new public key. Keep the
  previous public key until users have upgraded.

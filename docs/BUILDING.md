# Building and packaging

## Prerequisites

| Tool | Version | Needed for |
|---|---|---|
| Windows | 10 1903+ / 11 | Running and testing |
| .NET SDK | 8.0.x | Compiling the net48 WPF app |
| Inno Setup | 6.7+ (recommended; 7 works but check its license for commercial use) | The no-UAC installer; optional |
| Windows SDK / SDK BuildTools | 10.0.22621+ | MakeAppx/SignTool for MSIX; optional |
| PowerShell | 5.1+ or 7+ | Build scripts |

The app targets **.NET Framework 4.8**. The SDK supplies the compiler; reference
assemblies come from the build-time NuGet package
`Microsoft.NETFramework.ReferenceAssemblies.net48`. There are no runtime NuGet
dependencies.

## Quick build

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\bootstrap.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
```

`build.ps1` performs:

1. `dotnet build src\VoxSelect\VoxSelect.csproj -c Release`
2. builds and runs `tests\VoxSelect.Tests`
3. stages `dist\VoxSelect-install` and `dist\VoxSelect-portable`
4. creates `dist\VoxSelect-Portable-<version>.zip`
5. compiles `dist\VoxSelect-Setup-<version>.exe` when `ISCC.exe` is found
6. optionally builds an MSIX with `-MsixMode Store|Sideload`
7. creates `update-manifest.json` and, with a key, `update-manifest.sig`
8. writes `dist\SHA256SUMS.txt`

Useful switches:

```powershell
.\scripts\build.ps1 -SkipTests
.\scripts\build.ps1 -NoInstaller
.\scripts\build.ps1 -Version 1.1.1
.\scripts\build.ps1 -MsixMode Store -StoreIdentityName "123StoreId" `
  -StorePublisher "CN=PartnerCenterPublisher" -StorePublisherDisplayName "Piesong"
.\scripts\build.ps1 -MsixMode Sideload -MsixCertificatePath .\codesign.pfx
.\scripts\build.ps1 -UpdatePrivateKeyPath .\dist\update-keys\voxselect-update-private.xml
.\scripts\build.ps1 -DotnetPath .\.tools\dotnet\dotnet.exe -NuGetConfig .\.tools\NuGet.Config
```

PowerShell's execution policy may block unsigned scripts. The
`powershell -ExecutionPolicy Bypass -File` form only affects that process.

## Manual build

```powershell
dotnet build src\VoxSelect\VoxSelect.csproj -c Release
dotnet build tests\VoxSelect.Tests\VoxSelect.Tests.csproj -c Release
tests\VoxSelect.Tests\bin\Release\net48\VoxSelect.Tests.exe
```

The app is `VoxSelect.exe` plus `VoxSelect.exe.config`; no DLLs are copied. If
dependencies are added later, update `build.ps1` to copy them.

### Solution build

`dotnet build VoxSelect.sln -c Release` works. If parallel builds fail in a
constrained environment, use `-m:1`:

```powershell
dotnet build VoxSelect.sln -c Release -m:1
```

## Installer

The installer is `installer\VoxSelect.iss` and is compiled by Inno Setup:

```powershell
& "C:\Users\Public\InnoSetup6\ISCC.exe" /DMyAppVersion=1.1.0 installer\VoxSelect.iss
```

Key properties:

- `PrivilegesRequired=lowest` — no UAC.
- `DefaultDirName={localappdata}\Programs\VoxSelect` — per-user install.
- `MinVersion=10.0.18362` — Windows 10 1903+.
- Start menu shortcut; desktop shortcut optional.
- Ten setup languages: English, Simplified/Traditional Chinese, Japanese,
  German, Spanish, French, Polish, Czech, Arabic. The Chinese `.isl` files live
  in `installer/languages/`; the rest come from Inno Setup.
- The installed build does **not** include `portable.marker`, so settings go to
  `%APPDATA%\VoxSelect`.

Inno Setup is a build tool only and is not redistributed in the app.

## Portable ZIP

The portable folder contains:

```text
VoxSelect.exe
VoxSelect.exe.config
README.md
LICENSE
THIRD-PARTY-NOTICES.md
portable.marker
```

When `portable.marker` exists next to the executable, settings and logs are
written under `data\`. The ZIP does not include a `data` folder; it is created on
first run.

## MSIX

See [MSIX and Microsoft Store](MSIX_AND_STORE.md). In short:

```powershell
# Store submission: deliberately unsigned; Microsoft signs on ingestion.
.\packaging\make-msix.ps1 -Mode Store `
  -IdentityName "YourStoreIdentity" -Publisher "CN=Your Partner Center DN" `
  -PublisherDisplayName "Piesong"

# Sideload: sign with your own public code-signing certificate.
.\packaging\make-msix.ps1 -Mode Sideload `
  -IdentityName "VoxSelect.Sideload" -Publisher "CN=Your Name" `
  -CertificatePath .\codesign.pfx
```

The manifest template is `packaging/AppxManifest.template.xml`; assets are in
`packaging/Assets/`. The script searches `.tools\sdkbuildtools`, the Windows SDK,
and `PATH` for `makeappx.exe` / `signtool.exe`.

## Update manifest

See [Signed update manifest](UPDATE_MANIFEST.md):

```powershell
.\scripts\generate-update-key.ps1
# paste the public XML into Branding.UpdateManifestPublicKeyXml, rebuild
.\scripts\build.ps1 -UpdatePrivateKeyPath .\dist\update-keys\voxselect-update-private.xml
```

Never commit the private key. Add `VOXSELECT_UPDATE_PRIVATE_KEY_XML` as a GitHub
Actions secret for CI signing.

## Versioning

Version lives in these places:

1. `src\VoxSelect\VoxSelect.csproj` (`<Version>`, `<FileVersion>`,
   `<AssemblyVersion>`) — the single source of truth.
2. `src\VoxSelect\Core\Branding.cs` derives `Version` from the assembly.
3. `installer\VoxSelect.iss` has a fallback `MyAppVersion`; the build script
   passes `/DMyAppVersion=<csproj version>`.
4. The MSIX script derives the four-part package version from the csproj.
5. `CHANGELOG.md` and the release notes.

Bump the csproj version, rebuild, and the UI/update comparison follows
automatically.

## Code signing (recommended before public release)

Use your own public Authenticode certificate:

```powershell
$pwd = Read-Host -AsSecureString "PFX password"
.\scripts\sign-artifacts.ps1 -PfxPath .\codesign.pfx -Password $pwd
```

Or sign manually:

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 `
  /f certificate.pfx /p $env:CERT_PASSWORD `
  dist\VoxSelect-install\VoxSelect.exe
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 `
  /f certificate.pfx /p $env:CERT_PASSWORD `
  dist\VoxSelect-Setup-1.1.0.exe
```

Sign the executable **before** compiling the installer so both the app and
uninstaller are signed. Never commit a certificate or password. Store them in
GitHub Actions secrets or a hardware token.

MSIX signing is different: a Store package is signed by Microsoft, while a
sideload package must be signed with a certificate whose subject matches the
manifest Publisher. Do not use a self-signed certificate for public downloads.

## Offline / restricted network

The only NuGet package is the Microsoft .NET Framework reference-assembly
package. If nuget.org is unreachable, download it on another machine and use a
local package source, then pass `-NuGetConfig` to the build script. Do not commit
`.nupkg` files to the repository.

## Troubleshooting the build

| Symptom | Fix |
|---|---|
| `Could not find assembly System.Web` | Add both `System.Web` and `System.Web.Extensions` references; they are already in the csproj. |
| `IsExternalInit` missing | The polyfill in `Core/IsExternalInit.cs` is required for `init` setters on net48. |
| `System.Range` missing | Use `Substring`; .NET Framework 4.8 has no range types. |
| Inno Setup is not found | Install Inno Setup 6.7+ or use `-NoInstaller`; the portable ZIP still builds. |
| `ISCC` cannot find a language file | Keep `installer/languages/Chinese*.isl`, or install Inno Setup with its language files. |
| MakeAppx not found | Install the Windows SDK/build tools, or extract `Microsoft.Windows.SDK.BuildTools` into `.tools\sdkbuildtools`. |
| MSIX rejected during Store upload | Check that Identity/Publisher exactly match Partner Center and that the package is **unsigned**. |
| Access denied writing `dist` | Do not build inside a protected folder; build in your user profile. |
| App runs but speech fails | Install a Windows voice and an audio output device; check **Settings → Time & language → Speech**. |

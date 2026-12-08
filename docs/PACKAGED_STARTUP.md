# Startup in the Store/MSIX build

## Why the Store build did not start

An MSIX-packaged app has package identity. Windows does **not** honor
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` for packaged apps. The
installer build is unpackaged and its HKCU entry works; the Store build wrote the
same key, but Windows ignored it. That is why:

- Task Manager → Startup apps did not list VoxSelect for the Store build;
- VoxSelect did not start after a reboot;
- the EXE installer build worked normally.

## v1.3 solution

`packaging/AppxManifest.template.xml` declares a packaged startup task:

```xml
<desktop:Extension Category="windows.startupTask"
                   Executable="VoxSelectStartup.exe"
                   EntryPoint="Windows.FullTrustApplication">
  <desktop:StartupTask TaskId="VoxSelectStartup"
                       Enabled="false"
                       DisplayName="VoxSelect" />
</desktop:Extension>
```

At build time, `packaging/make-msix.ps1` copies `VoxSelect.exe` to
`VoxSelectStartup.exe` (plus its `.config`). The startup task launches that copy;
`App.xaml.cs` detects the file name and applies the `--autostart` argument. The
normal app then honors the existing **Start minimized** setting.

`PackagedStartupService` uses the WinRT `Windows.ApplicationModel.StartupTask`
API:

- `StartupTask.GetAsync("VoxSelectStartup").State` → toggle state;
- `RequestEnableAsync()` → enable (Windows may show a user prompt);
- `Disable()` → disable.

The app chooses this service only when `GetCurrentPackageFullName` shows package
identity. Portable/EXE installs keep using `HKCU\Run` (`StartupService`).

## What the user sees

1. Install/update the Store build and launch it once.
2. Turn on **Start with Windows** in VoxSelect.
3. Windows may show a startup-task permission prompt; accept it.
4. VoxSelect appears in **Task Manager → Startup apps** as `VoxSelect`.
5. At the next sign-in, the packaged task starts VoxSelect minimized (if Start
   minimized is enabled).

If the user disables the task in Task Manager, Windows reports
`DisabledByUser`; VoxSelect cannot re-enable it until the user allows it in Task
Manager. VoxSelect shows an explanatory status instead of silently pretending it
worked.

## Build validation

`make-msix.ps1` includes the startup copy and the extension. After packaging:

```powershell
.\scripts\validate-store-package.ps1 `
  -Msix .\dist\VoxSelect-1.3.0-x64-store.msix `
  -IdentityName "Piesong.VoxSelect" `
  -Publisher "CN=E5B65233-AB98-494B-81F5-26155932CA5E" `
  -PublisherDisplayName "Piesong"
```

The package must remain unsigned for Store ingestion.

## Unpackaged/installer build

The installer build uses:

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run\VoxSelect
```

with `--autostart`. It does not use the packaged startup task and does not need
the `VoxSelectStartup.exe` copy.

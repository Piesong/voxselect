# Contributing to VoxSelect

Thanks for helping. VoxSelect is a small, privacy-sensitive desktop utility;
small, focused changes are preferred over broad rewrites.

## Before you start

- Read `AGENTS.md` for the code map and invariants.
- For security issues, do **not** open a public issue; see `SECURITY.md`.
- For a large feature, open an issue describing the user problem and the
  proposed boundary before writing code.

## Development setup

1. Install the .NET 8 SDK.
2. Optional: install Inno Setup 6.7+ for the installer.
3. Run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 -NoInstaller
```

4. Run `src\VoxSelect\bin\Release\net48\VoxSelect.exe` from a normal desktop
   folder for speech/selection testing.

## Coding guidelines

- C# 12 syntax is available, but target APIs must exist in .NET Framework 4.8.
  Avoid range/index syntax and `record` without the polyfill.
- Keep WPF platform code in `Views`/`Services`; keep models and view models free
  of P/Invoke.
- No new runtime NuGet package without prior discussion, a permissive license,
  and an update to `THIRD-PARTY-NOTICES.md`.
- Never log selected text or clipboard contents.
- Escape speech text through `SsmlBuilder`.
- Add every user-visible string to both localization JSON files.
- Prefer explicit, small services and constructor injection over static state.
- Comments should explain *why*, not repeat *what*.

## Tests

Add a case to `tests/VoxSelect.Tests/Program.cs` for any parsing, persistence,
security, or formatting change. The harness uses a tiny `Assert` helper and
needs no external test framework.

For UI changes, include a screenshot in the PR and test:
- light and dark theme;
- English and Simplified Chinese;
- keyboard-only navigation;
- 100% and 200% display scaling if possible.

## Commit and pull request

- Keep commits focused; use imperative messages, e.g.
  `fix: restore clipboard after empty selection`.
- Describe the user-visible change and the test performed.
- Do not commit `dist/`, `.tools/`, `bin/`, `obj/`, logs, settings, certificates,
  or personal access tokens.
- By contributing, you agree that your contribution is licensed under the MIT
  license of this repository.

## Release-related changes

If you change versioning, packaging, the installer, or the update path, update
`docs/RELEASE_CHECKLIST.md` and `docs/BUILDING.md` in the same PR.

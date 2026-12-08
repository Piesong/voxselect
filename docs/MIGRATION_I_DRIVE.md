# Migration to `I:\deepseek-harness\windows_app_dev`

The project and its DeepSeek Harness sessions were moved from:

```text
C:\Users\haoyu\Documents\deepseek-harness\default-workspace
```

to:

```text
I:\deepseek-harness\windows_app_dev
```

The new path is the working copy. Do not edit the old folder and the new folder
in parallel.

## What was checked/fixed

- `git rev-parse --show-toplevel` returns `I:/deepseek-harness/windows_app_dev`.
- `origin` is still `https://github.com/Piesong/voxselect.git`; no remote
  contains the old absolute path.
- `.git/config` has no `core.worktree` pointing at the old folder.
- `.tools/NuGet.Config` no longer points at
  `...\default-workspace\.tools\localnuget`; the local source is relative
  (`localnuget`) with NuGet.org as fallback.
- All tracked source/document/installer paths are relative.
- A content comparison of the old and new trees (excluding `.git`, `.tools`,
  `bin`, `obj`, `dist`, caches) found no missing project files. The only
  differences are the intentional v1.3 source changes.
- The new workspace needs the same Windows sandbox permissions as the old one.
  If DSH reports a workspace write/ACL failure on `I:`, run the DSH ACL repair
  command once; the project files themselves are intact.

## Normal commands from the new path

```powershell
cd I:\deepseek-harness\windows_app_dev
git status
git log --oneline -3
git remote -v
```

Build with a normal medium-integrity PowerShell or Windows Terminal. DSH's
sandboxed low-integrity shell may be unable to write `.tools`/`bin`/`obj` until
its workspace grant is repaired; that is a sandbox permission issue, not a repo
path issue.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1
powershell -ExecutionPolicy Bypass -File .\scripts\test.ps1
```

## GitHub authentication

The remote is correct. Do not store a token in the repo or in `NuGet.Config`.

- `credential.helper=manager` uses Windows Credential Manager; it works from a
  normal interactive PowerShell.
- If `git ls-remote` fails with `schannel: AcquireCredentialsHandle failed:
  SEC_E_NO_CREDENTIALS`, this repository is configured to use OpenSSL:

```powershell
git config --local http.sslBackend openssl
git ls-remote --heads origin
```

The remote is unchanged; credential prompts still use Windows Credential
Manager. If the prompt cannot appear inside DSH, run Git from a normal Windows
Terminal.
- Optional check:

```powershell
git ls-remote --heads origin
```

If prompted, sign in to GitHub once; the credential is then reused.

## What to do with the old folder

Keep it as a read-only backup until you have completed one successful build and
release from `I:`.

1. Confirm the new repo is clean and builds:

```powershell
cd I:\deepseek-harness\windows_app_dev
git status --short
git log --oneline -1
```

2. Compare the old and new trees if desired (this does not modify either):

```powershell
robocopy "C:\Users\haoyu\Documents\deepseek-harness\default-workspace" `
  "I:\deepseek-harness\windows_app_dev" /L /E /NJH /NJS /NP
```

3. Rename the old folder rather than deleting it immediately:

```powershell
Rename-Item "C:\Users\haoyu\Documents\deepseek-harness\default-workspace" `
  "default-workspace.migrated-20261209"
```

4. After a successful v1.3 GitHub/Store release, delete the renamed backup:

```powershell
Remove-Item "C:\Users\haoyu\Documents\deepseek-harness\default-workspace.migrated-20261209" `
  -Recurse -Force
```

Do not copy the old `.tools` back over the new `.tools`; the new configuration is
path-correct.

## Old DeepSeek Harness workspace entry

`mover_list_sessions` still shows an empty workspace group:

```text
title: default-workspace
path:  C:\Users\haoyu\Documents\deepseek-harness\default-workspace
sessions: 0
```

The active sessions are in `Windows应用开发` at
`I:\deepseek-harness\windows_app_dev`. Remove the empty old workspace group from
the DSH workspace UI after you have verified the new one; do not remove the new
group.

## Generated folders

`bin`, `obj`, `dist`, `.tools` and test logs are intentionally untracked. After a
move, old `obj` files can contain old absolute paths in compiler/PDB metadata;
rebuild once under the new path. `scripts\build.ps1` recreates `dist` and the
test binaries.

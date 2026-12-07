# Roadmap items explained

This page explains the three unchecked Desktop/CI items in
[ROADMAP.md](ROADMAP.md). They are about **verification**, not new app features.

## 1. “Full manual PDF/Electron validation across Acrobat, Edge, Chrome, VS Code”

### What it means

VoxSelect already has a UI Automation path and a clipboard fallback. Electron
apps and PDF viewers have very different accessibility trees. This item means
running a repeatable matrix on real applications and recording whether the
selected text is read correctly, not just whether the app builds.

### Test matrix

Run on a clean Windows 11 desktop at 100% and 200% scaling:

| Application | Document | What to test |
|---|---|---|
| Microsoft Edge | Normal web page | Select a paragraph, press `Ctrl+Alt+S` |
| Microsoft Edge | PDF opened in Edge | Select text, read; test scanned PDF |
| Google Chrome | Normal web page | Select a paragraph, read |
| Google Chrome | PDF opened in Chrome | Select text, read |
| Adobe Acrobat Reader | Text PDF | Select a sentence/paragraph, read |
| Adobe Acrobat Reader | Scanned PDF | Confirm the expected “no text”/fallback behavior |
| VS Code | Editor text | Select code/comment, read |
| VS Code | Integrated terminal | Select terminal output, read |

Also test:

- UI Automation **on** and clipboard fallback **off**.
- Clipboard fallback **on** with a non-text clipboard item (image/files) and
  confirm the clipboard is restored.
- A long selection (more than the app’s text limit) and a selection containing
  `<`, `&`, and `>` to confirm SSML escaping.
- An elevated app (e.g. an admin Notepad) — expected result is a clear failure,
  not a bypass attempt.

### How to record it

1. Turn on **Settings → Reading → Clipboard fallback** as needed.
2. Open the application and select text.
3. Press the read shortcut.
4. Check the VoxSelect log (`%LOCALAPPDATA%\VoxSelect\logs`) for:
   `Selection read via UiAutomation` or `Selection read via Clipboard`, plus the
   length. Selection text is never logged.
5. Listen to the result and mark **Pass/Fail** in a copy of the matrix above.
6. For failures, open **Accessibility Insights for Windows** or `Inspect.exe`
   and record whether the element exposes `TextPattern`, `ValuePattern`, or
   neither. Add the failing app/version to the issue.

This item remains manual because installing Acrobat/Chrome/VS Code and reading
audio cannot be made deterministic without a desktop test host.

## 2. “Automated UI smoke test on a Windows 11 VM in CI”

### What it means

The repository has `scripts/ui-smoke.ps1`. It launches the app and checks that
the window, six navigation items, buttons, combo boxes, and localized labels
exist. The goal is to run it automatically for every release.

### Why standard GitHub-hosted runners are not enough

`windows-latest` is a **headless/non-interactive** runner. It can build and run
the console test harness, but it cannot reliably:

- show a real WPF window on an interactive desktop;
- use SAPI with an audio device;
- drive UI Automation against a foreground app;
- exercise the tray notification area.

Those tests work only in an interactive user session.

### What you need

1. A **Windows 11 VM or physical test machine**.
2. A **self-hosted GitHub Actions runner** on that machine.
3. A logged-in desktop session for the runner user (see the next section).
4. The built app and this repository checked out by the workflow.
5. Optionally a screenshot artifact from the smoke test.

**You do not need DeepSeek Harness (DSH) on the VM for GitHub Actions.** The
runner + repository + .NET SDK + built app are enough. Install DSH only if you
want an agent to drive/debug the tests interactively inside the VM.

### Minimal workflow shape

```yaml
name: Desktop smoke
on:
  workflow_dispatch:
  release:
    types: [published]

jobs:
  windows-ui:
    runs-on: [self-hosted, windows, x64, interactive]
    steps:
      - uses: actions/checkout@v4
      - name: Build
        shell: pwsh
        run: .\scripts\build.ps1 -SkipTests -NoInstaller
      - name: UI smoke
        shell: pwsh
        run: .\scripts\ui-smoke.ps1 -Executable .\dist\VoxSelect-install\VoxSelect.exe
      - name: Upload screenshot/logs
        if: always()
        uses: actions/upload-artifact@v4
        with:
          name: ui-smoke-logs
          path: |
            %LOCALAPPDATA%\VoxSelect\logs
```

The runner label `interactive` is a convention; configure the actual labels when
registering the runner.

## 3. “Automated desktop smoke test on a self-hosted Windows 11 runner”

### What it means

This is the same idea as item 2, but the runner is **your own machine/VM**, not
GitHub's hosted fleet. It can run:

- `scripts/test.ps1` (core tests);
- `scripts/ui-smoke.ps1` (WPF/UIA);
- a screenshot capture of the main page;
- optional app-specific selection tests with Notepad/Edge.

### Does it have to be inside a VM?

No. A VM is recommended because:

- it isolates test apps and settings;
- it can be reset;
- it can use a dedicated local test account;
- it avoids polluting your daily desktop.

Hyper-V, VMware, VirtualBox, or an Azure Windows 11 VM all work. A physical
spare Windows 11 PC is also valid.

### Critical detail: runner service vs interactive session

If you install the GitHub Actions runner as a **Windows service**, it runs in
Session 0. Session 0 has no interactive desktop, so WPF/UIA/SAPI UI tests will
fail or hang. You must run the runner **in the logged-in user's interactive
session**:

1. Create a dedicated local user, e.g. `voxselect-test`.
2. Enable **automatic sign-in** for that user (Sysinternals Autologon or
   `netplwiz`). A locked/disconnected RDP session usually keeps the desktop
   session alive, but test this on your VM.
3. Download the GitHub Actions runner and configure it with the `interactive`
   label.
4. Run `.\run.cmd` **from that logged-in desktop**, or create a Task Scheduler
   task triggered **At log on** that starts `run.cmd` in the user session.
5. Do **not** select “Run whether user is logged on or not” for the task; that
   moves it to a non-interactive session.
6. Keep the VM running and the session signed in during the job.

### Why this is separate from item 2

They are the same mechanism. Item 2 describes the goal (“run UI smoke in CI”);
item 3 describes the infrastructure (“self-hosted interactive runner”). You can
implement item 2 and 3 with one VM and one runner.

### Security note

Self-hosted runners on a **public** repository are dangerous: a fork pull
request could run code on your machine. Use a **private** repository for the
runner, restrict who can trigger workflows, and never store production secrets on
that VM. For a public repo, run desktop tests only on `workflow_dispatch` or
protected tags.

## What is intentionally not automated

- Listening to audio and judging voice quality.
- Installing/removing Windows language packs (requires Settings/admin and can
  change the VM).
- Testing elevated target apps (UIPI blocks synthetic input by design).
- Full PDF/Electron validation across proprietary apps.

Those remain manual release checks. See [TESTING.md](TESTING.md) for the current
manual acceptance matrix.

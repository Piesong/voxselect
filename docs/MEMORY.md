# Memory use and idle trimming

VoxSelect is WPF + .NET Framework 4.8. It cannot match the 20–25 MB private
working set of a native 32-bit Delphi/Win32 application such as Balabolka. The
WPF presentation stack, JIT, SAPI/System.Speech, UI Automation/WinRT projections
and the installed theme dictionaries all contribute.

## Why the numbers differ

- **Task Manager "Memory"** is a working set figure; it includes shared pages
  such as .NET Framework DLLs.
- **Private bytes** are pages committed only to VoxSelect. A WPF app often keeps
  60–100 MB private even when its working set is small.
- **Store vs EXE installer** figures can differ because of package identity,
  launch path, shared framework page residency, DPI/theme, and whether the
  settings window has been opened. VoxSelect does not intentionally allocate
  more in one packaging form.
- Opening the settings window loads six WPF pages and their templates. Background
  (tray-only) startup does not create that window.

## What v1.3 does

`MemoryTrimService`:

1. waits 45 seconds after startup for JIT/voice enumeration to settle;
2. checks whether speech is inactive and the settings window is hidden or
   minimized;
3. runs a full blocked GC and calls `EmptyWorkingSet` on the process;
4. logs working set and private bytes before/after;
5. repeats every ten minutes while idle, with a five-minute minimum interval;
6. trims immediately when the window is minimized or hidden (close-to-tray).

It never runs while speech is active, never touches selected text, and does not
run while the settings window is visible (to avoid paging out a window the user
is actively using).

## Expected result

On a 4K/200% test machine with the settings window hidden, a measured run went
from about **110 MB working set to about 1–7 MB working set** after the startup
trim; private bytes stayed around 80 MB. Task Manager will show the working-set
drop, but private memory may remain. Reopening the window will page some memory
back in; this is normal.

## Why not call `EmptyWorkingSet` constantly?

Aggressive trimming causes page faults and UI stutter. The service is deliberately
idle-gated and throttled. It is a mitigation, not a way to make WPF as small as a
native Win32 app.

## Diagnostics

The log records:

```text
Memory trim (startup): working set 103.1 -> 1.2 MB; private 81.4 -> 81.9 MB.
```

If memory keeps growing after repeated trims, check the log for exceptions,
number of installed voices, UIA-heavy apps, and whether the settings window is
open. A future version can add a per-service memory budget and lazy page creation.

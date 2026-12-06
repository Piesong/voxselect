using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Reads the current selection. UI Automation is preferred because it never touches the clipboard.
/// A guarded Ctrl+C fallback exists for applications that do not expose a TextPattern.
/// </summary>
public sealed class SelectionService
{
    private readonly ILogService _log;
    private readonly int _copyTimeoutMs;

    public SelectionService(ILogService log, int copyTimeoutMs = 900)
    {
        _log = log;
        _copyTimeoutMs = Math.Max(300, copyTimeoutMs);
    }

    public async Task<SelectionResult> ReadSelectedTextAsync(bool allowClipboardFallback)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == IntPtr.Zero)
        {
            return SelectionResult.None("No foreground window.");
        }

        var uiText = await Task.Run(() => TryReadWithAutomation(foreground)).ConfigureAwait(true);
        if (!string.IsNullOrWhiteSpace(uiText))
        {
            return BuildResult(uiText, SelectionSource.UiAutomation);
        }

        if (!allowClipboardFallback)
        {
            _log.Info("No UIAutomation selection; clipboard fallback is disabled.");
            return SelectionResult.None("No selected text was exposed by the active control.");
        }

        return await ReadWithClipboardAsync(foreground).ConfigureAwait(true);
    }

    private string? TryReadWithAutomation(IntPtr foreground)
    {
        try
        {
            var element = AutomationElement.FromHandle(foreground);
            var focused = AutomationElement.FocusedElement;
            if (element == null && focused == null)
            {
                return null;
            }

            var candidates = new List<AutomationElement>();
            if (focused != null)
            {
                candidates.Add(focused);
            }
            if (element != null && (focused == null || !ReferenceEquals(element, focused)))
            {
                candidates.Add(element);
            }

            // Chromium/Electron and some PDF viewers expose TextPattern on the
            // document element rather than on the focused child. Try both.
            if (element != null)
            {
                var document = element.FindFirst(
                    TreeScope.Descendants,
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));
                if (document != null && !candidates.Contains(document))
                {
                    candidates.Add(document);
                }
            }

            foreach (var target in candidates)
            {
                var text = TryReadTextPattern(target);
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }

            return null;
        }
        catch (Exception ex) when (ex is ElementNotAvailableException or InvalidOperationException or
                                       COMException or UnauthorizedAccessException)
        {
            _log.Info("UI Automation could not read the selection: " + ex.GetType().Name);
            return null;
        }
        catch (Exception ex)
        {
            _log.Warn("Unexpected UI Automation selection error.", ex);
            return null;
        }
    }

    private static string? TryReadTextPattern(AutomationElement target)
    {
        if (!target.TryGetCurrentPattern(TextPattern.Pattern, out var patternObject) ||
            patternObject is not TextPattern pattern)
        {
            return null;
        }

        var ranges = pattern.GetSelection();
        if (ranges == null || ranges.Length == 0)
        {
            return null;
        }

        var builder = new StringBuilder();
        foreach (var range in ranges)
        {
            var part = range.GetText(-1);
            if (string.IsNullOrEmpty(part))
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.AppendLine();
            }
            builder.Append(part);
        }

        return builder.Length == 0 ? null : builder.ToString();
    }

    private async Task<SelectionResult> ReadWithClipboardAsync(IntPtr foreground)
    {
        if (NativeMethods.GetForegroundWindow() != foreground)
        {
            return SelectionResult.None("The active window changed before the selection could be read.");
        }

        var snapshot = ClipboardSnapshot.Capture();
        if (!snapshot.IsComplete)
        {
            _log.Info("Clipboard fallback skipped because the clipboard could not be backed up safely.");
            return SelectionResult.None("The clipboard contains data that VoxSelect could not back up safely.");
        }

        var sequenceBefore = NativeMethods.GetClipboardSequenceNumber();
        try
        {
            if (!SendCopyShortcut())
            {
                return SelectionResult.None("Windows blocked the copy shortcut. Try selecting the text in a non-elevated window.");
            }

            var changed = false;
            var deadline = DateTime.UtcNow.AddMilliseconds(_copyTimeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(30).ConfigureAwait(true);
                if (NativeMethods.GetClipboardSequenceNumber() != sequenceBefore)
                {
                    changed = true;
                    break;
                }

                if (NativeMethods.GetForegroundWindow() != foreground)
                {
                    return SelectionResult.None("The active window changed before the selection could be read.");
                }
            }

            if (!changed)
            {
                _log.Info("Clipboard did not change after Ctrl+C. The target may be elevated or not support copying.");
                return SelectionResult.None("No selection was copied. The target window may be elevated or may not support copying.");
            }

            string? text = null;
            try
            {
                text = Clipboard.ContainsText(TextDataFormat.UnicodeText)
                    ? Clipboard.GetText(TextDataFormat.UnicodeText)
                    : Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (Exception ex)
            {
                _log.Warn("Could not read the copied clipboard text.", ex);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return SelectionResult.None("The copied selection was empty.");
            }

            return BuildResult(text, SelectionSource.Clipboard);
        }
        finally
        {
            // Always put the user's clipboard back, even when reading failed.
            snapshot.Restore(_log);
        }
    }

    private SelectionResult BuildResult(string? rawText, SelectionSource source)
    {
        var text = SsmlBuilder.Sanitize(rawText, SsmlBuilder.MaxTextLength);
        var truncated = rawText != null && rawText.Length > SsmlBuilder.MaxTextLength;
        _log.Info($"Selection read via {source}; length={text.Length}; truncated={truncated}.");
        return text.Length == 0
            ? SelectionResult.None("The selected text was empty.")
            : SelectionResult.From(text, source, truncated);
    }

    private bool SendCopyShortcut()
    {
        // Release the global-shortcut modifiers first; otherwise Ctrl+Alt+C can be delivered.
        SendKey(NativeMethods.VkControl, up: true);
        SendKey(NativeMethods.VkMenu, up: true);
        SendKey(NativeMethods.VkShift, up: true);
        SendKey(NativeMethods.VkLWin, up: true);
        SendKey(NativeMethods.VkRWin, up: true);
        Thread.Sleep(25);

        SendKey(NativeMethods.VkControl, up: false);
        SendKey(NativeMethods.VkC, up: false);
        SendKey(NativeMethods.VkC, up: true);
        SendKey(NativeMethods.VkControl, up: true);
        Thread.Sleep(25);
        return true;
    }

    private static void SendKey(ushort virtualKey, bool up)
    {
        var input = new NativeMethods.INPUT
        {
            type = NativeMethods.InputKeyboard,
            U = new NativeMethods.InputUnion
            {
                ki = new NativeMethods.KEYBDINPUT
                {
                    wVk = virtualKey,
                    wScan = 0,
                    dwFlags = up ? NativeMethods.KeyEventKeyUp : 0,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            }
        };

        var sent = NativeMethods.SendInput(1, new[] { input }, Marshal.SizeOf(typeof(NativeMethods.INPUT)));
        if (sent == 0)
        {
            // UIPI blocks synthetic input to elevated windows; callers handle the empty clipboard case.
            _ = Marshal.GetLastWin32Error();
        }
    }
}

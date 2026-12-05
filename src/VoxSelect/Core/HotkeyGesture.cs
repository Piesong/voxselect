using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace VoxSelect.Core;

/// <summary>
/// A global shortcut stored as a stable, human-readable string (for example "Ctrl+Alt+S").
/// Parsing is deliberately strict so a malformed settings file cannot register a dangerous key.
/// </summary>
public sealed class HotkeyGesture : IEquatable<HotkeyGesture>
{
    public HotkeyGesture(ModifierKeys modifiers, Key key)
    {
        Modifiers = modifiers;
        Key = key;
    }

    public ModifierKeys Modifiers { get; }
    public Key Key { get; }

    public bool IsValid
    {
        get
        {
            if (Key == Key.None || IsModifierKey(Key))
            {
                return false;
            }

            if (Modifiers != ModifierKeys.None)
            {
                return true;
            }

            // Bare function keys are safe; bare letters would swallow normal typing.
            return Key >= Key.F1 && Key <= Key.F24;
        }
    }

    public static bool TryParse(string? text, out HotkeyGesture? gesture)
    {
        gesture = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var tokens = text!.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim())
            .Where(t => t.Length > 0)
            .ToArray();
        if (tokens.Length < 1)
        {
            return false;
        }

        var modifiers = ModifierKeys.None;
        Key? key = null;
        foreach (var token in tokens)
        {
            if (TryParseModifier(token, out var modifier))
            {
                modifiers |= modifier;
                continue;
            }

            if (key != null || !TryParseKey(token, out var parsedKey))
            {
                return false;
            }

            key = parsedKey;
        }

        if (key == null)
        {
            return false;
        }

        var candidate = new HotkeyGesture(modifiers, key.Value);
        if (!candidate.IsValid)
        {
            return false;
        }

        gesture = candidate;
        return true;
    }

    public static HotkeyGesture Parse(string text) =>
        TryParse(text, out var gesture) ? gesture! : throw new FormatException("Invalid hotkey: " + text);

    public string ToStorageString()
    {
        var builder = new StringBuilder();
        if (Modifiers.HasFlag(ModifierKeys.Control)) builder.Append("Ctrl+");
        if (Modifiers.HasFlag(ModifierKeys.Alt)) builder.Append("Alt+");
        if (Modifiers.HasFlag(ModifierKeys.Shift)) builder.Append("Shift+");
        if (Modifiers.HasFlag(ModifierKeys.Windows)) builder.Append("Win+");
        builder.Append(KeyName(Key));
        return builder.ToString();
    }

    public override string ToString() => ToStorageString();

    public bool Equals(HotkeyGesture? other) =>
        other != null && Modifiers == other.Modifiers && Key == other.Key;

    public override bool Equals(object? obj) => Equals(obj as HotkeyGesture);

    public override int GetHashCode() => ((int)Modifiers * 397) ^ (int)Key;

    public static bool IsModifierKey(Key key) =>
        key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;

    private static bool TryParseModifier(string token, out ModifierKeys modifier)
    {
        switch (token.Trim().ToLowerInvariant())
        {
            case "ctrl":
            case "control":
                modifier = ModifierKeys.Control;
                return true;
            case "alt":
                modifier = ModifierKeys.Alt;
                return true;
            case "shift":
                modifier = ModifierKeys.Shift;
                return true;
            case "win":
            case "windows":
                modifier = ModifierKeys.Windows;
                return true;
            default:
                modifier = ModifierKeys.None;
                return false;
        }
    }

    private static bool TryParseKey(string token, out Key key)
    {
        key = Key.None;
        var value = token.Trim();
        if (value.Length == 1)
        {
            var c = char.ToUpperInvariant(value[0]);
            if (c is >= 'A' and <= 'Z')
            {
                key = (Key)Enum.Parse(typeof(Key), c.ToString());
                return true;
            }
            if (c is >= '0' and <= '9')
            {
                key = (Key)Enum.Parse(typeof(Key), "D" + c);
                return true;
            }
        }

        switch (value.ToLowerInvariant())
        {
            case "space": key = Key.Space; return true;
            case "enter":
            case "return": key = Key.Enter; return true;
            case "tab": key = Key.Tab; return true;
            case "escape":
            case "esc": key = Key.Escape; return true;
            case "backspace": key = Key.Back; return true;
            case "delete":
            case "del": key = Key.Delete; return true;
            case "insert":
            case "ins": key = Key.Insert; return true;
            case "home": key = Key.Home; return true;
            case "end": key = Key.End; return true;
            case "pageup":
            case "pgup": key = Key.PageUp; return true;
            case "pagedown":
            case "pgdn": key = Key.PageDown; return true;
            case "up":
            case "arrowup": key = Key.Up; return true;
            case "down":
            case "arrowdown": key = Key.Down; return true;
            case "left":
            case "arrowleft": key = Key.Left; return true;
            case "right":
            case "arrowright": key = Key.Right; return true;
            case "printscreen": key = Key.PrintScreen; return true;
            case "pause": key = Key.Pause; return true;
            case "scrolllock": key = Key.Scroll; return true;
            case "numlock": key = Key.NumLock; return true;
            case "capslock": key = Key.CapsLock; return true;
            case "plus": key = Key.OemPlus; return true;
            case "minus": key = Key.OemMinus; return true;
            case "comma": key = Key.OemComma; return true;
            case "period": key = Key.OemPeriod; return true;
            case "slash": key = Key.OemQuestion; return true;
            case "semicolon": key = Key.OemSemicolon; return true;
            case "quote": key = Key.OemQuotes; return true;
            case "backslash": key = Key.OemPipe; return true;
            case "bracketleft": key = Key.OemOpenBrackets; return true;
            case "bracketright": key = Key.OemCloseBrackets; return true;
            case "tilde": key = Key.OemTilde; return true;
        }

        if (value.Length >= 2 && value[0] is 'f' or 'F' &&
            int.TryParse(value.Substring(1), out var function) && function is >= 1 and <= 24)
        {
            key = Key.F1 + (function - 1);
            return true;
        }

        if (value.StartsWith("num", StringComparison.OrdinalIgnoreCase) &&
            value.Length == 4 && char.IsDigit(value[3]))
        {
            key = Key.NumPad0 + (value[3] - '0');
            return true;
        }

        return false;
    }

    private static string KeyName(Key key)
    {
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((int)key - (int)Key.D0).ToString();
        }
        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return "Num" + ((int)key - (int)Key.NumPad0);
        }
        if (key is >= Key.A and <= Key.Z)
        {
            return key.ToString();
        }
        if (key is >= Key.F1 and <= Key.F24)
        {
            return key.ToString();
        }

        return key switch
        {
            Key.Back => "Backspace",
            Key.Escape => "Esc",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            Key.PrintScreen => "PrintScreen",
            Key.Scroll => "ScrollLock",
            Key.OemPlus => "Plus",
            Key.OemMinus => "Minus",
            Key.OemComma => "Comma",
            Key.OemPeriod => "Period",
            Key.OemQuestion => "Slash",
            Key.OemSemicolon => "Semicolon",
            Key.OemQuotes => "Quote",
            Key.OemPipe => "Backslash",
            Key.OemOpenBrackets => "BracketLeft",
            Key.OemCloseBrackets => "BracketRight",
            Key.OemTilde => "Tilde",
            _ => key.ToString()
        };
    }
}

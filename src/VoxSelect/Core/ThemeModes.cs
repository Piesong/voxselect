using System;

namespace VoxSelect.Core;

/// <summary>
/// The three theme choices presented in Settings and the tray menu.
/// High contrast always wins over this preference.
/// </summary>
public static class ThemeModes
{
    public const string System = "system";
    public const string Light = "light";
    public const string Dark = "dark";

    public static bool IsSupported(string? value) =>
        string.Equals(value, System, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(value, Light, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(value, Dark, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string? value)
    {
        if (string.Equals(value, Light, StringComparison.OrdinalIgnoreCase))
        {
            return Light;
        }
        if (string.Equals(value, Dark, StringComparison.OrdinalIgnoreCase))
        {
            return Dark;
        }
        return System;
    }
}

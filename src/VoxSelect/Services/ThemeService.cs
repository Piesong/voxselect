using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Follows the Windows app light/dark preference and the user's accent color.
/// The visual language is Fluent-inspired; no third-party UI framework is required.
/// </summary>
public sealed class ThemeService : IDisposable
{
    private readonly ILogService _log;
    private ResourceDictionary? _themeDictionary;
    private bool _initialized;

    public ThemeService(ILogService log)
    {
        _log = log;
    }

    public bool IsDark { get; private set; }
    public bool IsHighContrast => SystemParameters.HighContrast;
    public string Mode { get; private set; } = ThemeModes.System;
    public event EventHandler? ThemeChanged;

    public void Initialize(string? themeMode)
    {
        Mode = ThemeModes.Normalize(themeMode);
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Apply(Mode, raiseEvent: false);
        _initialized = true;
    }

    /// <summary>
    /// Applies system/light/dark while preserving the Windows high-contrast override.
    /// </summary>
    public void Apply(string? themeMode, bool raiseEvent = true)
    {
        Mode = ThemeModes.Normalize(themeMode);
        var highContrast = SystemParameters.HighContrast;
        var dark = Mode switch
        {
            ThemeModes.Dark => true,
            ThemeModes.Light => false,
            _ => IsDarkTheme()
        };
        IsDark = dark;

        if (Application.Current == null)
        {
            return;
        }

        var resources = Application.Current.Resources;
        if (_themeDictionary != null)
        {
            resources.MergedDictionaries.Remove(_themeDictionary);
        }

        var source = highContrast
            ? "Themes/HighContrast.xaml"
            : dark ? "Themes/Dark.xaml" : "Themes/Light.xaml";
        try
        {
            _themeDictionary = new ResourceDictionary
            {
                Source = new Uri(source, UriKind.Relative)
            };
            resources.MergedDictionaries.Add(_themeDictionary);
        }
        catch (Exception ex)
        {
            _log.Warn("Could not load theme dictionary " + source, ex);
        }

        ApplyAccent(resources, highContrast);
        if (raiseEvent && _initialized)
        {
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void ApplyWindowTheme(Window window)
    {
        if (window == null)
        {
            return;
        }

        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero)
            {
                return;
            }

            var dark = IsDark ? 1 : 0;
            if (NativeMethods.DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0)
            {
                NativeMethods.DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));
            }

            var rounded = 2; // DWMWCP_ROUND
            NativeMethods.DwmSetWindowAttribute(handle, 33, ref rounded, sizeof(int));

            // WindowStyle=None disables DWM transitions for custom chrome.
            // Re-enable the native minimize/restore/close transitions; 0 means
            // "transitions allowed" for DWMWA_TRANSITIONS_FORCEDISABLED.
            var transitionsDisabled = 0;
            NativeMethods.DwmSetWindowAttribute(handle, 3, ref transitionsDisabled, sizeof(int));
        }
        catch (Exception ex)
        {
            _log.Warn("Could not apply DWM window attributes.", ex);
        }
    }

    private static bool IsDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            return value is int intValue && intValue == 0;
        }
        catch
        {
            return false;
        }
    }

    private void ApplyAccent(ResourceDictionary resources, bool highContrast)
    {
        if (highContrast)
        {
            return;
        }

        var accent = ReadAccentColor() ?? (IsDark
            ? Color.FromRgb(0x4C, 0xC2, 0xFF)
            : Color.FromRgb(0x00, 0x67, 0xC0));
        var hover = IsDark ? Lighten(accent, 0.14) : Lighten(accent, 0.10);
        var pressed = Darken(accent, 0.12);
        var text = Luminance(accent) > 0.58 ? Colors.Black : Colors.White;

        SetBrush(resources, "AccentBrush", accent);
        SetBrush(resources, "AccentHoverBrush", hover);
        SetBrush(resources, "AccentPressedBrush", pressed);
        SetBrush(resources, "AccentTextBrush", text);
        SetBrush(resources, "AccentSubtleBrush", Color.FromArgb(0x2E, accent.R, accent.G, accent.B));
        SetBrush(resources, "FocusBrush", accent);
    }

    private static Color? ReadAccentColor()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM");
            var raw = key?.GetValue("ColorizationColor");
            if (raw is int intValue)
            {
                var packed = unchecked((uint)intValue);
                var a = (byte)((packed >> 24) & 0xFF);
                var r = (byte)((packed >> 16) & 0xFF);
                var g = (byte)((packed >> 8) & 0xFF);
                var b = (byte)(packed & 0xFF);
                if (a == 0)
                {
                    a = 255;
                }

                // Completely gray "automatic" accents are not useful for a primary action color.
                if (Math.Abs(r - g) < 4 && Math.Abs(g - b) < 4)
                {
                    return null;
                }

                return Color.FromArgb(a, r, g, b);
            }
        }
        catch
        {
            // Fall through to the brand accent.
        }

        return null;
    }

    private static void SetBrush(ResourceDictionary resources, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        resources[key] = brush;
    }

    private static Color Lighten(Color color, double amount)
    {
        var r = (byte)Math.Min(255, color.R + (255 - color.R) * amount);
        var g = (byte)Math.Min(255, color.G + (255 - color.G) * amount);
        var b = (byte)Math.Min(255, color.B + (255 - color.B) * amount);
        return Color.FromArgb(color.A, r, g, b);
    }

    private static Color Darken(Color color, double amount)
    {
        var r = (byte)Math.Max(0, color.R * (1 - amount));
        var g = (byte)Math.Max(0, color.G * (1 - amount));
        var b = (byte)Math.Max(0, color.B * (1 - amount));
        return Color.FromArgb(color.A, r, g, b);
    }

    private static double Luminance(Color color) =>
        (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255.0;

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.VisualStyle or
            UserPreferenceCategory.Color or UserPreferenceCategory.Accessibility)
        {
            // Manual light/dark must not be overwritten by Windows color changes,
            // but high-contrast changes must still be honored.
            if (e.Category != UserPreferenceCategory.Accessibility &&
                !string.Equals(Mode, ThemeModes.System, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.BeginInvoke(new Action(() => Apply(Mode)));
            }
            else
            {
                Apply(Mode);
            }
        }
    }

    public void Dispose()
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
    }
}

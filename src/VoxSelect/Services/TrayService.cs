using System;
using System.Drawing;
using System.IO;
using System.Windows;
using Forms = System.Windows.Forms;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Native notification-area icon and menu. Kept deliberately small and independent of the window.
/// Every label is resolved from L.Tray.* at build time so switching the UI language rebuilds
/// the menu rather than leaving a stale English or raw-key menu behind.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly ILogService _log;
    private readonly LocalizationService _loc;
    private readonly Forms.NotifyIcon _icon;
    private Forms.ContextMenuStrip? _menu;
    private Forms.ToolStripMenuItem? _enabledItem;
    private Forms.ToolStripMenuItem? _speakItem;
    private Forms.ToolStripMenuItem? _stopItem;
    private readonly System.Collections.Generic.List<Forms.ToolStripMenuItem> _themeItems = new();
    private bool _enabled;
    private bool _speaking;
    private string _themeMode = ThemeModes.System;

    public event EventHandler? ToggleEnabledRequested;
    public event EventHandler? SpeakRequested;
    public event EventHandler? StopRequested;
    public event EventHandler? ReadClipboardRequested;
    public event EventHandler? NextVoiceRequested;
    public event Action<string>? ThemeModeRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? CheckUpdatesRequested;
    public event EventHandler? AboutRequested;
    public event EventHandler? DonateRequested;
    public event EventHandler? ExitRequested;

    public TrayService(ILogService log, LocalizationService loc)
    {
        _log = log;
        _loc = loc;
        _icon = new Forms.NotifyIcon
        {
            Icon = LoadIcon(),
            Visible = true,
            Text = Branding.ProductName
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                SettingsRequested?.Invoke(this, EventArgs.Empty);
            }
        };
        _icon.DoubleClick += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);
        RebuildMenu();
    }

    public void UpdateTheme(string? mode)
    {
        _themeMode = ThemeModes.Normalize(mode);
        foreach (var item in _themeItems)
        {
            item.Checked = string.Equals(item.Tag as string, _themeMode, StringComparison.OrdinalIgnoreCase);
        }
    }

    public void UpdateState(bool enabled, bool speaking)
    {
        _enabled = enabled;
        _speaking = speaking;
        if (_enabledItem != null)
        {
            _enabledItem.Checked = enabled;
        }
        if (_speakItem != null)
        {
            _speakItem.Enabled = enabled;
        }
        if (_stopItem != null)
        {
            _stopItem.Enabled = speaking;
        }

        _icon.Text = Truncate(
            $"{Branding.ProductName} — {_loc.Get(enabled ? "L.Tray.Tooltip.On" : "L.Tray.Tooltip.Off")}",
            63);
    }

    public void RebuildMenu()
    {
        var old = _menu;
        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = CreateMenuFont(),
            Renderer = new Forms.ToolStripProfessionalRenderer(),
            RightToLeft = _loc.IsRightToLeft ? Forms.RightToLeft.Yes : Forms.RightToLeft.No
        };

        _enabledItem = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Enable"))
        {
            Checked = _enabled,
            CheckOnClick = false
        };
        _enabledItem.Click += (_, _) => ToggleEnabledRequested?.Invoke(this, EventArgs.Empty);

        _speakItem = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Speak")) { Enabled = _enabled };
        _speakItem.Click += (_, _) => SpeakRequested?.Invoke(this, EventArgs.Empty);

        var readClipboard = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.ReadClipboard"));
        readClipboard.Click += (_, _) => ReadClipboardRequested?.Invoke(this, EventArgs.Empty);

        var nextVoice = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.NextVoice"));
        nextVoice.Click += (_, _) => NextVoiceRequested?.Invoke(this, EventArgs.Empty);

        _stopItem = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Stop")) { Enabled = _speaking };
        _stopItem.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);

        var theme = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Theme"));
        _themeItems.Clear();
        foreach (var (code, key) in new[]
                 {
                     (ThemeModes.System, "L.General.Theme.System"),
                     (ThemeModes.Light, "L.General.Theme.Light"),
                     (ThemeModes.Dark, "L.General.Theme.Dark")
                 })
        {
            var item = new Forms.ToolStripMenuItem(_loc.Get(key))
            {
                Tag = code,
                Checked = string.Equals(code, _themeMode, StringComparison.OrdinalIgnoreCase),
                CheckOnClick = false
            };
            item.Click += (_, _) => ThemeModeRequested?.Invoke(code);
            _themeItems.Add(item);
            theme.DropDownItems.Add(item);
        }

        var settings = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Settings"));
        settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        var updates = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.CheckUpdates"));
        updates.Click += (_, _) => CheckUpdatesRequested?.Invoke(this, EventArgs.Empty);

        var about = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.About"));
        about.Click += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);

        var donate = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Donate"));
        donate.Click += (_, _) => DonateRequested?.Invoke(this, EventArgs.Empty);

        var exit = new Forms.ToolStripMenuItem(_loc.Get("L.Tray.Exit"));
        exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            _enabledItem,
            _speakItem,
            readClipboard,
            nextVoice,
            _stopItem,
            new Forms.ToolStripSeparator(),
            theme,
            settings,
            updates,
            about,
            donate,
            new Forms.ToolStripSeparator(),
            exit
        });

        _icon.ContextMenuStrip = menu;
        _icon.Text = Truncate(
            $"{Branding.ProductName} — {_loc.Get(_enabled ? "L.Tray.Tooltip.On" : "L.Tray.Tooltip.Off")}",
            63);
        _menu = menu;
        old?.Dispose();
    }

    public void ShowBalloon(string title, string message, Forms.ToolTipIcon icon = Forms.ToolTipIcon.Info)
    {
        try
        {
            _icon.ShowBalloonTip(3500, Truncate(title, 63), Truncate(message, 250), icon);
        }
        catch (Exception ex)
        {
            _log.Warn("Could not show a tray notification.", ex);
        }
    }

    private Font CreateMenuFont()
    {
        try
        {
            if (_loc.CurrentLanguage.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
            {
                return new Font("Microsoft YaHei UI", 9f);
            }
            if (_loc.CurrentLanguage.StartsWith("ja-", StringComparison.OrdinalIgnoreCase))
            {
                return new Font("Yu Gothic UI", 9f);
            }
            return new Font("Segoe UI", 9f);
        }
        catch
        {
            return System.Drawing.SystemFonts.MenuFont;
        }
    }

    private static Icon LoadIcon()
    {
        try
        {
            var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/VoxSelect.ico"));
            if (resource != null)
            {
                using var stream = resource.Stream;
                return new Icon(stream);
            }
        }
        catch
        {
            // Fall back to the icon Windows extracted from the executable.
        }

        try
        {
            var path = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
            if (!string.IsNullOrEmpty(path))
            {
                return Icon.ExtractAssociatedIcon(path) ?? SystemIcons.Application;
            }
        }
        catch
        {
            // Ignore.
        }

        return SystemIcons.Application;
    }

    private static string Truncate(string value, int max) =>
        string.IsNullOrEmpty(value) || value.Length <= max ? value : value.Substring(0, max);

    public void Dispose()
    {
        try
        {
            _icon.Visible = false;
            _icon.Dispose();
            _menu?.Dispose();
        }
        catch (Exception ex)
        {
            _log.Warn("Could not dispose the tray icon.", ex);
        }
    }
}

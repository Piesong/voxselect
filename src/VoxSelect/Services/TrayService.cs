using System;
using System.Drawing;
using System.IO;
using System.Windows;
using Forms = System.Windows.Forms;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Native notification-area icon and menu. Kept deliberately small and independent of the window.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly ILogService _log;
    private readonly LocalizationService _loc;
    private readonly Forms.NotifyIcon _icon;
    private Forms.ContextMenuStrip? _menu;
    private Forms.ToolStripMenuItem? _enabledItem;
    private Forms.ToolStripMenuItem? _stopItem;
    private bool _enabled;
    private bool _speaking;

    public event EventHandler? ToggleEnabledRequested;
    public event EventHandler? SpeakRequested;
    public event EventHandler? StopRequested;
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

    public void UpdateState(bool enabled, bool speaking)
    {
        _enabled = enabled;
        _speaking = speaking;
        if (_enabledItem != null)
        {
            _enabledItem.Checked = enabled;
        }
        if (_stopItem != null)
        {
            _stopItem.Enabled = speaking;
        }

        _icon.Text = Truncate($"{Branding.ProductName} — {_loc.Get(enabled ? "L.Tray.Tooltip.On" : "L.Tray.Tooltip.Off")}", 63);
    }

    public void RebuildMenu()
    {
        var old = _menu;
        var menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            Font = new Font("Segoe UI", 9f),
            Renderer = new Forms.ToolStripProfessionalRenderer()
        };

        _enabledItem = new Forms.ToolStripMenuItem(_loc.Get("Tray.Enable"))
        {
            Checked = _enabled,
            CheckOnClick = false
        };
        _enabledItem.Click += (_, _) => ToggleEnabledRequested?.Invoke(this, EventArgs.Empty);

        var speak = new Forms.ToolStripMenuItem(_loc.Get("Tray.Speak"));
        speak.Click += (_, _) => SpeakRequested?.Invoke(this, EventArgs.Empty);

        _stopItem = new Forms.ToolStripMenuItem(_loc.Get("Tray.Stop")) { Enabled = _speaking };
        _stopItem.Click += (_, _) => StopRequested?.Invoke(this, EventArgs.Empty);

        var settings = new Forms.ToolStripMenuItem(_loc.Get("Tray.Settings"));
        settings.Click += (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty);

        var updates = new Forms.ToolStripMenuItem(_loc.Get("Tray.CheckUpdates"));
        updates.Click += (_, _) => CheckUpdatesRequested?.Invoke(this, EventArgs.Empty);

        var about = new Forms.ToolStripMenuItem(_loc.Get("Tray.About"));
        about.Click += (_, _) => AboutRequested?.Invoke(this, EventArgs.Empty);

        var donate = new Forms.ToolStripMenuItem(_loc.Get("Tray.Donate"));
        donate.Click += (_, _) => DonateRequested?.Invoke(this, EventArgs.Empty);

        var exit = new Forms.ToolStripMenuItem(_loc.Get("Tray.Exit"));
        exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            _enabledItem,
            speak,
            _stopItem,
            new Forms.ToolStripSeparator(),
            settings,
            updates,
            about,
            donate,
            new Forms.ToolStripSeparator(),
            exit
        });

        _icon.ContextMenuStrip = menu;
        _menu = menu;
        if (old != null)
        {
            old.Dispose();
        }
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

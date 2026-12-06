using System;
using System.Diagnostics;
using VoxSelect.Core;

namespace VoxSelect.Services;

public sealed class ShellService
{
    private readonly ILogService _log;

    public ShellService(ILogService log)
    {
        _log = log;
    }

    public bool OpenHttps(string? url, out string error)
    {
        error = string.Empty;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            error = "Only HTTPS links can be opened.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not open a browser link.", ex);
            error = ex.Message;
            return false;
        }
    }

    public bool OpenWindowsSettings(string page, out string error)
    {
        error = string.Empty;
        if (!string.Equals(page, "speech", StringComparison.OrdinalIgnoreCase))
        {
            error = "Unsupported Windows Settings page.";
            return false;
        }

        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:speech") { UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not open Windows Speech settings.", ex);
            error = ex.Message;
            return false;
        }
    }

    public bool OpenFolder(string path, out string error)
    {
        error = string.Empty;
        try
        {
            if (!System.IO.Directory.Exists(path))
            {
                error = "The folder does not exist.";
                return false;
            }

            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
            return true;
        }
        catch (Exception ex)
        {
            _log.Warn("Could not open a folder.", ex);
            error = ex.Message;
            return false;
        }
    }
}

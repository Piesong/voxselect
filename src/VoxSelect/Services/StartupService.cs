using System;
using System.IO;
using Microsoft.Win32;
using VoxSelect.Core;

namespace VoxSelect.Services;

public interface IStartupService
{
    bool IsEnabled(string executablePath);
    bool SetEnabled(bool enabled, string executablePath, out string error);
}

/// <summary>
/// Uses the per-user Run key only. This never requires administrator rights.
/// </summary>
public sealed class StartupService : IStartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "VoxSelect";

    public bool IsEnabled(string executablePath)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
            var value = key?.GetValue(ValueName) as string;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = Normalize(value!);
            return string.Equals(normalized, Normalize(executablePath), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public bool SetEnabled(bool enabled, string executablePath, out string error)
    {
        error = string.Empty;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
            if (key == null)
            {
                error = "The per-user startup registry key is unavailable.";
                return false;
            }

            if (enabled)
            {
                if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
                {
                    error = "The application executable was not found.";
                    return false;
                }

                key.SetValue(ValueName, $"\"{executablePath}\" --autostart", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, false);
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string Normalize(string value)
    {
        var text = value.Trim();
        if (text.StartsWith("\"", StringComparison.Ordinal))
        {
            var closing = text.IndexOf('"', 1);
            if (closing > 1)
            {
                return text.Substring(1, closing - 1);
            }
        }

        var argumentIndex = text.IndexOf(" --", StringComparison.OrdinalIgnoreCase);
        return argumentIndex > 0 ? text.Substring(0, argumentIndex) : text;
    }
}

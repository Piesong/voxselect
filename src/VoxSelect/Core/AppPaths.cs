using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace VoxSelect.Core;

/// <summary>
/// Resolves the two supported storage layouts:
/// portable = data next to the executable; installed = per-user AppData.
/// </summary>
public static class AppPaths
{
    public static string BaseDirectory { get; private set; } = AppDomain.CurrentDomain.BaseDirectory;
    public static bool IsPortable { get; private set; }
    public static string DataDirectory { get; private set; } = string.Empty;
    public static string LogDirectory { get; private set; } = string.Empty;
    public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");

    public static void Initialize(IEnumerable<string> args)
    {
        BaseDirectory = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var argList = args?.ToArray() ?? Array.Empty<string>();
        var forcedPortable = argList.Any(a => string.Equals(a, "--portable", StringComparison.OrdinalIgnoreCase));
        var marker = File.Exists(Path.Combine(BaseDirectory, "portable.marker"));
        IsPortable = forcedPortable || marker;

        if (IsPortable)
        {
            DataDirectory = Path.Combine(BaseDirectory, "data");
            LogDirectory = Path.Combine(DataDirectory, "logs");
        }
        else
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            DataDirectory = Path.Combine(appData, Branding.ProductName);
            LogDirectory = Path.Combine(localAppData, Branding.ProductName, "logs");
        }

        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(LogDirectory);
    }

    public static bool HasArgument(IEnumerable<string> args, string value) =>
        (args ?? Array.Empty<string>()).Any(a => string.Equals(a, value, StringComparison.OrdinalIgnoreCase));
}

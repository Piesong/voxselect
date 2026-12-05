using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Builds a small diagnostics archive with logs and environment details. Selection and clipboard
/// contents are never stored by VoxSelect, so they cannot leak into this archive.
/// </summary>
public sealed class DiagnosticsService
{
    private readonly ILogService _log;
    private readonly string _settingsPath;

    public DiagnosticsService(ILogService log, string settingsPath)
    {
        _log = log;
        _settingsPath = settingsPath;
    }

    public string CreateArchive(string destinationPath)
    {
        var temp = Path.Combine(Path.GetTempPath(), "VoxSelect-diagnostics-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            foreach (var logFile in Directory.GetFiles(_log.LogDirectory, "*.log*"))
            {
                File.Copy(logFile, Path.Combine(temp, Path.GetFileName(logFile)), true);
            }

            File.WriteAllText(Path.Combine(temp, "system-info.txt"), BuildSystemInfo(), new UTF8Encoding(false));
            if (File.Exists(_settingsPath))
            {
                File.Copy(_settingsPath, Path.Combine(temp, "settings.json"), true);
            }

            if (File.Exists(destinationPath))
            {
                File.Delete(destinationPath);
            }

            ZipFile.CreateFromDirectory(temp, destinationPath, CompressionLevel.Optimal, false);
            _log.Info("Diagnostics archive created: " + Path.GetFileName(destinationPath));
            return destinationPath;
        }
        catch (Exception ex)
        {
            _log.Error("Could not create diagnostics archive.", ex);
            throw;
        }
        finally
        {
            try
            {
                Directory.Delete(temp, true);
            }
            catch
            {
                // Ignore cleanup failure.
            }
        }
    }

    private static string BuildSystemInfo() =>
        new StringBuilder()
            .AppendLine($"{Branding.ProductName} {Branding.VersionLabel}")
            .AppendLine($"OS: {Environment.OSVersion.VersionString}")
            .AppendLine($"64-bit process: {Environment.Is64BitProcess}")
            .AppendLine($"CLR: {Environment.Version}")
            .AppendLine($"UI culture: {System.Globalization.CultureInfo.CurrentUICulture.Name}")
            .AppendLine($"Portable: {AppPaths.IsPortable}")
            .AppendLine($"Data directory: {AppPaths.DataDirectory}")
            .AppendLine($"Log directory: {AppPaths.LogDirectory}")
            .AppendLine($"Generated: {DateTimeOffset.Now:O}")
            .ToString();
}

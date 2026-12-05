using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace VoxSelect.Core;

/// <summary>
/// Small dependency-free rolling logger. Deliberately never accepts clipboard or selection content.
/// </summary>
public sealed class LogService : ILogService, IDisposable
{
    private const long MaxLogBytes = 2 * 1024 * 1024;
    private const int KeepFiles = 12;
    private readonly object _sync = new();
    private readonly string _directory;
    private StreamWriter? _writer;
    private DateTime _writerDate;
    private bool _disabled;

    public LogService(string directory)
    {
        _directory = directory;
        try
        {
            Directory.CreateDirectory(_directory);
            Prune();
        }
        catch
        {
            _disabled = true;
        }
    }

    public string LogDirectory => _directory;

    public void Info(string message) => Write("INFO", message, null);
    public void Warn(string message, Exception? exception = null) => Write("WARN", message, exception);
    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    public void WriteStartupBanner(bool portable)
    {
        Info($"Starting {Branding.ProductName} {Branding.VersionLabel}; OS={Environment.OSVersion.VersionString}; " +
             $"CLR={Environment.Version}; culture={CultureInfo.CurrentUICulture.Name}; portable={portable}");
    }

    public void WriteCrash(string context, Exception exception)
    {
        Write("FATAL", context, exception);
        try
        {
            var path = Path.Combine(_directory, $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            var text = new StringBuilder()
                .AppendLine($"{Branding.ProductName} {Branding.VersionLabel} crash report")
                .AppendLine($"Time: {DateTimeOffset.Now:O}")
                .AppendLine($"OS: {Environment.OSVersion.VersionString}")
                .AppendLine($"CLR: {Environment.Version}")
                .AppendLine($"Context: {context}")
                .AppendLine()
                .AppendLine(exception.ToString())
                .ToString();
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }
        catch
        {
            // A crash reporter must never throw.
        }
    }

    private void Write(string level, string message, Exception? exception)
    {
        if (_disabled)
        {
            return;
        }

        try
        {
            lock (_sync)
            {
                EnsureWriter();
                if (_writer == null)
                {
                    return;
                }

                var safeMessage = (message ?? string.Empty).Replace("\r", " ").Replace("\n", " ");
                if (safeMessage.Length > 4000)
                {
                    safeMessage = safeMessage.Substring(0, 4000) + "…";
                }

                _writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {safeMessage}");
                if (exception != null)
                {
                    _writer.WriteLine(exception);
                }

                _writer.Flush();
            }
        }
        catch
        {
            _disabled = true;
        }
    }

    private void EnsureWriter()
    {
        var today = DateTime.Today;
        if (_writer != null && _writerDate == today)
        {
            if (_writer.BaseStream.Length < MaxLogBytes)
            {
                return;
            }

            _writer.Dispose();
            _writer = null;
            var current = CurrentPath(today);
            var rotated = current + ".1";
            try
            {
                if (File.Exists(rotated))
                {
                    File.Delete(rotated);
                }
                File.Move(current, rotated);
            }
            catch
            {
                // Keep appending if rotation is blocked.
                _writer = new StreamWriter(current, true, new UTF8Encoding(false));
                _writerDate = today;
                return;
            }
        }

        _writer?.Dispose();
        _writerDate = today;
        _writer = new StreamWriter(CurrentPath(today), true, new UTF8Encoding(false));
    }

    private string CurrentPath(DateTime date) =>
        Path.Combine(_directory, $"voxselect-{date:yyyy-MM-dd}.log");

    private void Prune()
    {
        var files = new DirectoryInfo(_directory)
            .GetFiles("voxselect-*.log*")
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Skip(KeepFiles)
            .ToArray();
        foreach (var file in files)
        {
            try
            {
                file.Delete();
            }
            catch
            {
                // Ignore cleanup failures.
            }
        }
    }

    public void Flush()
    {
        try
        {
            lock (_sync)
            {
                _writer?.Flush();
            }
        }
        catch
        {
            // Ignore.
        }
    }

    public void Dispose()
    {
        try
        {
            lock (_sync)
            {
                _writer?.Dispose();
                _writer = null;
            }
        }
        catch
        {
            // Ignore.
        }
    }
}

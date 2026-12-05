using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace VoxSelect.Core;

/// <summary>
/// Loads and atomically saves settings. A corrupt file is quarantined and the last good backup is tried.
/// </summary>
public sealed class SettingsService
{
    private readonly object _sync = new();
    private readonly string _path;
    private readonly ILogService _log;
    private readonly JavaScriptSerializer _serializer = new()
    {
        MaxJsonLength = 1024 * 1024,
        RecursionLimit = 32
    };

    public SettingsService(string path, ILogService log)
    {
        _path = path;
        _log = log;
    }

    public string SettingsPath => _path;

    public AppSettings Load()
    {
        lock (_sync)
        {
            if (!File.Exists(_path))
            {
                _log.Info("No settings file yet; using defaults.");
                return new AppSettings().Normalize();
            }

            if (TryLoad(_path, out var settings, out var error))
            {
                _log.Info("Settings loaded.");
                return settings;
            }

            _log.Warn("Settings file is invalid; quarantining it.", error);
            Quarantine(_path);

            var backup = _path + ".bak";
            Exception? backupError = null;
            if (File.Exists(backup) && TryLoad(backup, out settings, out backupError))
            {
                _log.Warn("Recovered settings from the previous backup.");
                return settings;
            }

            if (backupError != null)
            {
                _log.Warn("Settings backup could not be read.", backupError);
            }

            return new AppSettings().Normalize();
        }
    }

    public bool Save(AppSettings settings)
    {
        if (settings == null)
        {
            return false;
        }

        lock (_sync)
        {
            var temp = _path + ".tmp";
            var backup = _path + ".bak";
            try
            {
                var directory = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                settings.Normalize();
                var json = _serializer.Serialize(settings);
                File.WriteAllText(temp, json, new UTF8Encoding(false));

                if (File.Exists(_path))
                {
                    try
                    {
                        File.Replace(temp, _path, backup, true);
                    }
                    catch (Exception replaceError)
                    {
                        _log.Warn("Atomic settings replace failed; using copy fallback.", replaceError);
                        File.Copy(temp, _path, true);
                        File.Delete(temp);
                    }
                }
                else
                {
                    File.Move(temp, _path);
                }

                return true;
            }
            catch (Exception ex)
            {
                _log.Error("Could not save settings.", ex);
                try
                {
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch
                {
                    // Ignore cleanup failure.
                }

                return false;
            }
        }
    }

    private bool TryLoad(string path, out AppSettings settings, out Exception? error)
    {
        settings = new AppSettings();
        error = null;
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new InvalidDataException("Settings file is empty.");
            }

            var loaded = _serializer.Deserialize<AppSettings>(json);
            if (loaded == null)
            {
                throw new InvalidDataException("Settings JSON did not contain an object.");
            }

            settings = loaded.Normalize();
            return true;
        }
        catch (Exception ex)
        {
            error = ex;
            return false;
        }
    }

    private void Quarantine(string path)
    {
        try
        {
            var destination = path + $".corrupt-{DateTime.Now:yyyyMMdd-HHmmss}";
            File.Move(path, destination);
            _log.Warn($"Corrupt settings moved to {Path.GetFileName(destination)}.");
        }
        catch (Exception ex)
        {
            _log.Warn("Could not quarantine the corrupt settings file.", ex);
        }
    }
}

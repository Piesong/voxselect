using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using VoxSelect.Core;

namespace VoxSelect.Services;

public sealed class LanguageOption
{
    public LanguageOption(string code, string displayName)
    {
        Code = code;
        DisplayName = displayName;
    }

    public string Code { get; }
    public string DisplayName { get; }

    public override string ToString() => DisplayName;
}

/// <summary>
/// Loads embedded JSON string tables into WPF resource dictionaries so XAML can use DynamicResource.
/// </summary>
public sealed class LocalizationService
{
    public const string SystemLanguage = "system";
    private readonly Dictionary<string, Dictionary<string, string>> _tables = new(StringComparer.OrdinalIgnoreCase);
    private readonly JavaScriptSerializer _serializer = new() { MaxJsonLength = 1024 * 1024 };
    private readonly ILogService? _log;
    private ResourceDictionary? _activeDictionary;
    private Dictionary<string, string> _active = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _fallback = new(StringComparer.OrdinalIgnoreCase);

    public LocalizationService(ILogService? log = null)
    {
        _log = log;
    }

    public event EventHandler? LanguageChanged;

    public string CurrentLanguage { get; private set; } = "en-US";

    public IReadOnlyList<LanguageOption> Languages { get; } = new[]
    {
        new LanguageOption(SystemLanguage, "System / 跟随系统"),
        new LanguageOption("en-US", "English"),
        new LanguageOption("zh-CN", "简体中文")
    };

    public void Initialize(string? languageSetting)
    {
        LoadTable("en-US");
        LoadTable("zh-CN");
        if (!_tables.TryGetValue("en-US", out var fallback) || fallback.Count == 0)
        {
            _fallback = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _log?.Error("The embedded en-US localization table could not be loaded.");
        }
        else
        {
            _fallback = fallback;
        }

        Apply(languageSetting, raiseEvent: false);
    }

    public void Apply(string? languageSetting, bool raiseEvent = true)
    {
        var resolved = Resolve(languageSetting);
        if (!_tables.TryGetValue(resolved, out var table) || table.Count == 0)
        {
            resolved = "en-US";
            table = _fallback;
        }

        CurrentLanguage = resolved;
        _active = table;
        var dictionary = new ResourceDictionary();
        foreach (var pair in table)
        {
            dictionary[pair.Key] = pair.Value;
        }

        var resources = Application.Current?.Resources;
        if (resources != null)
        {
            if (_activeDictionary != null)
            {
                resources.MergedDictionaries.Remove(_activeDictionary);
            }

            resources.MergedDictionaries.Add(dictionary);
            _activeDictionary = dictionary;
        }

        if (raiseEvent)
        {
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public string Get(string key)
    {
        if (_active.TryGetValue(key, out var value))
        {
            return value;
        }
        if (_fallback.TryGetValue(key, out value))
        {
            return value;
        }
        return key;
    }

    public string Format(string key, params object[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, Get(key), args);
        }
        catch (FormatException)
        {
            return Get(key);
        }
    }

    public static string Resolve(string? languageSetting)
    {
        if (string.Equals(languageSetting, "en-US", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(languageSetting, "zh-CN", StringComparison.OrdinalIgnoreCase))
        {
            return languageSetting!;
        }

        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? "zh-CN"
            : "en-US";
    }

    public static string SystemDisplayName =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase)
            ? "简体中文（系统）"
            : "English (system)";

    private void LoadTable(string code)
    {
        try
        {
            var resource = Application.GetResourceStream(
                new Uri($"pack://application:,,,/Assets/Localization/{code}.json", UriKind.Absolute));
            if (resource == null)
            {
                _tables[code] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _log?.Warn($"Localization resource {code}.json was not found.");
                return;
            }

            using var stream = resource.Stream;
            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            var table = _serializer.Deserialize<Dictionary<string, string>>(json)
                        ?? new Dictionary<string, string>();
            _tables[code] = new Dictionary<string, string>(table, StringComparer.OrdinalIgnoreCase);
            _log?.Info($"Localization loaded: {code} ({table.Count} strings).");
        }
        catch (Exception ex)
        {
            _tables[code] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _log?.Warn($"Could not load localization {code}.json.", ex);
        }
    }
}

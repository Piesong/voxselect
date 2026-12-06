using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media;
using VoxSelect.Core;

namespace VoxSelect.Services;

public sealed class LanguageOption : INotifyPropertyChanged
{
    private string _displayName;

    public LanguageOption(string code, string displayName, string nativeName, string englishName)
    {
        Code = code;
        _displayName = displayName;
        NativeName = nativeName;
        EnglishName = englishName;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Code { get; }
    public string DisplayName
    {
        get => _displayName;
        internal set
        {
            if (string.Equals(_displayName, value, StringComparison.Ordinal))
            {
                return;
            }
            _displayName = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayName)));
        }
    }

    public string NativeName { get; }
    public string EnglishName { get; }

    public override string ToString() => DisplayName;
}

/// <summary>
/// Loads embedded JSON string tables into WPF resource dictionaries so XAML can use DynamicResource.
/// Also owns the UI font stack and culture used for dates/culture names, so an English UI on a
/// Chinese Windows installation does not leak Chinese date or culture strings.
/// </summary>
public sealed class LocalizationService
{
    public const string SystemLanguage = LanguageCatalog.SystemLanguage;

    private readonly Dictionary<string, Dictionary<string, string>> _tables = new(StringComparer.OrdinalIgnoreCase);
    private readonly JavaScriptSerializer _serializer = new() { MaxJsonLength = 1024 * 1024 };
    private readonly ILogService? _log;
    private readonly List<LanguageOption> _languages = new();
    private ResourceDictionary? _activeDictionary;
    private Dictionary<string, string> _active = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, string> _fallback = new(StringComparer.OrdinalIgnoreCase);

    public LocalizationService(ILogService? log = null)
    {
        _log = log;
        _languages.Add(new LanguageOption(SystemLanguage, "System", "System", "System"));
        foreach (var item in LanguageCatalog.All)
        {
            _languages.Add(new LanguageOption(item.Code, item.NativeName, item.NativeName, item.EnglishName));
        }
    }

    public event EventHandler? LanguageChanged;

    public string CurrentLanguage { get; private set; } = "en-US";
    public CultureInfo CurrentCulture => CultureInfo.GetCultureInfo(CurrentLanguage);
    public bool IsRightToLeft => CurrentCulture.TextInfo.IsRightToLeft;

    public IReadOnlyList<LanguageOption> Languages => _languages;

    public void Initialize(string? languageSetting)
    {
        foreach (var item in LanguageCatalog.All)
        {
            LoadTable(item.Code);
        }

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
        _languages[0].DisplayName = Get("L.Language.System");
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
            ApplyFontStack(resources);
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
            return string.Format(CurrentCulture, Get(key), args);
        }
        catch (FormatException)
        {
            return Get(key);
        }
    }

    public string FormatDate(DateTimeOffset value, string format = "g") =>
        value.ToLocalTime().ToString(format, CurrentCulture);

    public string GetCultureDisplayName(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return cultureName ?? string.Empty;
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            return CurrentLanguage.StartsWith("zh-", StringComparison.OrdinalIgnoreCase)
                ? culture.NativeName
                : culture.EnglishName;
        }
        catch (CultureNotFoundException)
        {
            return cultureName ?? string.Empty;
        }
    }

    public static bool IsSupported(string? code) => LanguageCatalog.IsSupported(code);

    public static string Resolve(string? languageSetting)
    {
        if (!string.IsNullOrWhiteSpace(languageSetting) &&
            !string.Equals(languageSetting, SystemLanguage, StringComparison.OrdinalIgnoreCase))
        {
            var exact = LanguageCatalog.Find(languageSetting);
            if (exact != null)
            {
                return exact.Code;
            }
        }

        var ui = CultureInfo.CurrentUICulture;
        if (ui.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            return ui.Name.IndexOf("TW", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   ui.Name.IndexOf("HK", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   ui.Name.IndexOf("MO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   ui.Name.IndexOf("Hant", StringComparison.OrdinalIgnoreCase) >= 0
                ? "zh-TW"
                : "zh-CN";
        }

        return ui.TwoLetterISOLanguageName.ToLowerInvariant() switch
        {
            "ja" => "ja-JP",
            "de" => "de-DE",
            "es" => "es-ES",
            "fr" => "fr-FR",
            "pl" => "pl-PL",
            "cs" => "cs-CZ",
            "ar" => "ar-SA",
            _ => "en-US"
        };
    }

    private void ApplyFontStack(ResourceDictionary resources)
    {
        var language = CurrentLanguage;
        string textFont;
        string displayFont;
        if (language.StartsWith("zh-", StringComparison.OrdinalIgnoreCase))
        {
            textFont = "Microsoft YaHei UI, Microsoft YaHei, Segoe UI, Arial";
            displayFont = "Microsoft YaHei UI, Microsoft YaHei, Segoe UI, Arial";
        }
        else if (language.StartsWith("ja-", StringComparison.OrdinalIgnoreCase))
        {
            textFont = "Yu Gothic UI, Meiryo UI, Segoe UI, Arial";
            displayFont = "Yu Gothic UI, Meiryo UI, Segoe UI, Arial";
        }
        else if (language.StartsWith("ar-", StringComparison.OrdinalIgnoreCase))
        {
            textFont = "Segoe UI, Tahoma, Arial";
            displayFont = "Segoe UI, Tahoma, Arial";
        }
        else
        {
            textFont = "Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI, Yu Gothic UI, Arial";
            displayFont = "Segoe UI Variable Display, Segoe UI, Microsoft YaHei UI, Yu Gothic UI, Arial";
        }

        resources["AppFont"] = new FontFamily(textFont);
        resources["DisplayFont"] = new FontFamily(displayFont);
    }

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

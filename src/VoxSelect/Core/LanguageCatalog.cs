using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxSelect.Core;

public sealed class LanguageDescriptor
{
    public LanguageDescriptor(string code, string nativeName, string englishName)
    {
        Code = code;
        NativeName = nativeName;
        EnglishName = englishName;
    }

    public string Code { get; }
    public string NativeName { get; }
    public string EnglishName { get; }
}

/// <summary>
/// UI languages supported by the embedded string tables. Keeping this in Core lets
/// settings validation and the localization service share one source of truth.
/// </summary>
public static class LanguageCatalog
{
    public const string SystemLanguage = "system";

    public static readonly IReadOnlyList<LanguageDescriptor> All = new[]
    {
        new LanguageDescriptor("en-US", "English", "English"),
        new LanguageDescriptor("zh-CN", "简体中文", "Chinese (Simplified)"),
        new LanguageDescriptor("zh-TW", "繁體中文", "Chinese (Traditional)"),
        new LanguageDescriptor("ja-JP", "日本語", "Japanese"),
        new LanguageDescriptor("de-DE", "Deutsch", "German"),
        new LanguageDescriptor("es-ES", "Español", "Spanish"),
        new LanguageDescriptor("fr-FR", "Français", "French"),
        new LanguageDescriptor("pl-PL", "Polski", "Polish"),
        new LanguageDescriptor("cs-CZ", "Čeština", "Czech"),
        new LanguageDescriptor("ar-SA", "العربية", "Arabic")
    };

    public static bool IsSupported(string? code) =>
        !string.IsNullOrWhiteSpace(code) &&
        (string.Equals(code, SystemLanguage, StringComparison.OrdinalIgnoreCase) ||
         All.Any(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase)));

    public static LanguageDescriptor? Find(string? code) =>
        All.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));
}

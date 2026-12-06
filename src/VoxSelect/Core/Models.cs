using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace VoxSelect.Core;

public enum SelectionSource
{
    None,
    UiAutomation,
    Clipboard
}

public sealed class SelectionResult
{
    public string Text { get; init; } = string.Empty;
    public SelectionSource Source { get; init; }
    public string? Error { get; init; }
    public bool Truncated { get; init; }

    public bool HasText => !string.IsNullOrWhiteSpace(Text);

    public static SelectionResult None(string? error = null, bool truncated = false) =>
        new() { Text = string.Empty, Source = SelectionSource.None, Error = error, Truncated = truncated };

    public static SelectionResult From(string text, SelectionSource source, bool truncated = false) =>
        new() { Text = text, Source = source, Truncated = truncated };
}

public sealed class VoiceOption : INotifyPropertyChanged
{
    private string _displayName;

    public VoiceOption(
        string name,
        string displayName,
        string cultureName,
        string gender,
        bool isInstallable = false,
        string? installName = null)
    {
        Name = name;
        _displayName = displayName;
        CultureName = cultureName;
        Gender = gender;
        IsInstallable = isInstallable;
        InstallName = installName;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name { get; }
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
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Label)));
        }
    }

    public string CultureName { get; }
    public string Gender { get; }
    public bool IsInstallable { get; }
    public string? InstallName { get; }

    public string Label => IsInstallable ? DisplayName : $"{DisplayName}  ·  {CultureName}";

    public override string ToString() => Label;
}

public sealed class MicrosoftVoiceDescriptor
{
    public MicrosoftVoiceDescriptor(string name, string displayName, string cultureName)
    {
        Name = name;
        DisplayName = displayName;
        CultureName = cultureName;
    }

    public string Name { get; }
    public string DisplayName { get; }
    public string CultureName { get; }
}

/// <summary>
/// Known Microsoft desktop voices. Windows owns the actual download/install flow, so
/// VoxSelect only surfaces a curated list and opens the official Speech settings page.
/// </summary>
public static class MicrosoftVoiceCatalog
{
    public static readonly IReadOnlyList<MicrosoftVoiceDescriptor> All = new[]
    {
        new MicrosoftVoiceDescriptor("Microsoft Zira Desktop", "Microsoft Zira", "en-US"),
        new MicrosoftVoiceDescriptor("Microsoft David Desktop", "Microsoft David", "en-US"),
        new MicrosoftVoiceDescriptor("Microsoft Mark", "Microsoft Mark", "en-US"),
        new MicrosoftVoiceDescriptor("Microsoft Hazel Desktop", "Microsoft Hazel", "en-GB"),
        new MicrosoftVoiceDescriptor("Microsoft George", "Microsoft George", "en-GB"),
        new MicrosoftVoiceDescriptor("Microsoft Huihui Desktop", "Microsoft Huihui", "zh-CN"),
        new MicrosoftVoiceDescriptor("Microsoft Yaoyao Desktop", "Microsoft Yaoyao", "zh-CN"),
        new MicrosoftVoiceDescriptor("Microsoft Kangkang Desktop", "Microsoft Kangkang", "zh-CN"),
        new MicrosoftVoiceDescriptor("Microsoft Yating Desktop", "Microsoft Yating", "zh-TW"),
        new MicrosoftVoiceDescriptor("Microsoft Hanhan Desktop", "Microsoft Hanhan", "zh-TW"),
        new MicrosoftVoiceDescriptor("Microsoft Zhiwei Desktop", "Microsoft Zhiwei", "zh-TW"),
        new MicrosoftVoiceDescriptor("Microsoft Haruka Desktop", "Microsoft Haruka", "ja-JP"),
        new MicrosoftVoiceDescriptor("Microsoft Ichiro Desktop", "Microsoft Ichiro", "ja-JP"),
        new MicrosoftVoiceDescriptor("Microsoft Ayumi Desktop", "Microsoft Ayumi", "ja-JP"),
        new MicrosoftVoiceDescriptor("Microsoft Hedda Desktop", "Microsoft Hedda", "de-DE"),
        new MicrosoftVoiceDescriptor("Microsoft Katja Desktop", "Microsoft Katja", "de-DE"),
        new MicrosoftVoiceDescriptor("Microsoft Stefan Desktop", "Microsoft Stefan", "de-DE"),
        new MicrosoftVoiceDescriptor("Microsoft Helena Desktop", "Microsoft Helena", "es-ES"),
        new MicrosoftVoiceDescriptor("Microsoft Laura Desktop", "Microsoft Laura", "es-ES"),
        new MicrosoftVoiceDescriptor("Microsoft Pablo Desktop", "Microsoft Pablo", "es-ES"),
        new MicrosoftVoiceDescriptor("Microsoft Hortense Desktop", "Microsoft Hortense", "fr-FR"),
        new MicrosoftVoiceDescriptor("Microsoft Julie Desktop", "Microsoft Julie", "fr-FR"),
        new MicrosoftVoiceDescriptor("Microsoft Paul Desktop", "Microsoft Paul", "fr-FR"),
        new MicrosoftVoiceDescriptor("Microsoft Paulina Desktop", "Microsoft Paulina", "pl-PL"),
        new MicrosoftVoiceDescriptor("Microsoft Vlasta Desktop", "Microsoft Vlasta", "cs-CZ"),
        new MicrosoftVoiceDescriptor("Microsoft Naayf Desktop", "Microsoft Naayf", "ar-SA"),
        new MicrosoftVoiceDescriptor("Microsoft Elsa Desktop", "Microsoft Elsa", "it-IT"),
        new MicrosoftVoiceDescriptor("Microsoft Cosimo Desktop", "Microsoft Cosimo", "it-IT"),
        new MicrosoftVoiceDescriptor("Microsoft Irina Desktop", "Microsoft Irina", "ru-RU"),
        new MicrosoftVoiceDescriptor("Microsoft Pavel", "Microsoft Pavel", "ru-RU"),
        new MicrosoftVoiceDescriptor("Microsoft Heami Desktop", "Microsoft Heami", "ko-KR")
    };
}

public sealed class UpdateInfo
{
    public string Version { get; init; } = string.Empty;
    public string TagName { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Notes { get; init; } = string.Empty;
    public string ReleaseUrl { get; init; } = string.Empty;
    public DateTimeOffset? PublishedAt { get; init; }
    public bool ManifestVerified { get; init; }
    public string? ManifestError { get; init; }
    public System.Collections.Generic.IReadOnlyDictionary<string, string>? AssetHashes { get; init; }
}

public enum UpdateCheckStatus
{
    NotConfigured,
    UpToDate,
    UpdateAvailable,
    Failed
}

public sealed class UpdateCheckResult
{
    public UpdateCheckStatus Status { get; init; }
    public UpdateInfo? Update { get; init; }
    public string? Error { get; init; }

    public static UpdateCheckResult NotConfigured(string? error = null) =>
        new() { Status = UpdateCheckStatus.NotConfigured, Error = error };

    public static UpdateCheckResult UpToDate() => new() { Status = UpdateCheckStatus.UpToDate };

    public static UpdateCheckResult Available(UpdateInfo update) =>
        new() { Status = UpdateCheckStatus.UpdateAvailable, Update = update };

    public static UpdateCheckResult Failed(string error) =>
        new() { Status = UpdateCheckStatus.Failed, Error = error };
}

using System;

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

public sealed class VoiceOption
{
    public VoiceOption(
        string name,
        string displayName,
        string cultureName,
        string gender)
    {
        Name = name;
        DisplayName = displayName;
        CultureName = cultureName;
        Gender = gender;
    }

    public string Name { get; }
    public string DisplayName { get; }
    public string CultureName { get; }
    public string Gender { get; }

    public string Label => $"{DisplayName}  -  {CultureName}";

    public override string ToString() => Label;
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

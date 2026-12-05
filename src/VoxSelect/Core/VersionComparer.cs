using System;

namespace VoxSelect.Core;

public static class VersionComparer
{
    /// <summary>
    /// Returns true only when candidate is a strictly newer numeric version than current.
    /// Prerelease tags are intentionally ignored by the stable updater.
    /// </summary>
    public static bool IsNewer(string? current, string? candidate)
    {
        if (!TryParseCore(current, out var currentVersion) || !TryParseCore(candidate, out var candidateVersion))
        {
            return false;
        }

        return candidateVersion > currentVersion;
    }

    public static bool TryParseCore(string? value, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value!.Trim();
        if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase))
        {
            text = text.Substring(1);
        }

        var metadata = text.IndexOf('+');
        if (metadata >= 0)
        {
            text = text.Substring(0, metadata);
        }

        var prerelease = text.IndexOf('-');
        if (prerelease >= 0)
        {
            text = text.Substring(0, prerelease);
        }

        var parts = text.Split('.');
        if (parts.Length is < 2 or > 4)
        {
            return false;
        }

        var numbers = new int[4];
        for (var i = 0; i < parts.Length; i++)
        {
            if (!int.TryParse(parts[i], out var number) || number < 0)
            {
                return false;
            }
            numbers[i] = number;
        }

        version = new Version(numbers[0], numbers[1], numbers[2], numbers[3]);
        return true;
    }
}

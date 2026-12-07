using System;
using System.Collections.Generic;
using System.Linq;

namespace VoxSelect.Core;

public sealed class ReadingProfile
{
    public int Rate { get; set; }
    public int Pitch { get; set; }
    public int Volume { get; set; } = 100;

    public ReadingProfile Clone() => new() { Rate = Rate, Pitch = Pitch, Volume = Volume };
}

public sealed class AppSettings
{
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public bool Enabled { get; set; } = true;
    public string ReadHotkey { get; set; } = "Ctrl+Alt+S";
    public string StopHotkey { get; set; } = "Ctrl+Alt+X";
    public string NextVoiceHotkey { get; set; } = "Ctrl+Alt+L";
    public bool ClipboardFallback { get; set; } = true;
    public bool AutoCheckUpdates { get; set; } = true;
    public string LastUpdateCheckUtc { get; set; } = string.Empty;
    public bool RunAtStartup { get; set; }
    public bool CloseToTray { get; set; } = true;
    public bool StartMinimized { get; set; } = true;
    public string UiLanguage { get; set; } = "system";
    public string ThemeMode { get; set; } = ThemeModes.System;
    public string SelectedVoice { get; set; } = string.Empty;
    public Dictionary<string, string> VoiceByCulture { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, ReadingProfile> Profiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Repairs values that could have been edited by hand or corrupted. Never trusts persisted data.
    /// </summary>
    public AppSettings Normalize()
    {
        SchemaVersion = CurrentSchemaVersion;
        ReadHotkey = NormalizeHotkey(ReadHotkey, "Ctrl+Alt+S");
        StopHotkey = NormalizeHotkey(StopHotkey, "Ctrl+Alt+X");
        NextVoiceHotkey = NormalizeHotkey(NextVoiceHotkey, "Ctrl+Alt+L");
        if (string.Equals(ReadHotkey, StopHotkey, StringComparison.OrdinalIgnoreCase))
        {
            StopHotkey = "Ctrl+Alt+X";
            if (string.Equals(ReadHotkey, StopHotkey, StringComparison.OrdinalIgnoreCase))
            {
                ReadHotkey = "Ctrl+Alt+S";
            }
        }

        if (string.Equals(NextVoiceHotkey, ReadHotkey, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(NextVoiceHotkey, StopHotkey, StringComparison.OrdinalIgnoreCase))
        {
            NextVoiceHotkey = "Ctrl+Alt+L";
            if (string.Equals(NextVoiceHotkey, ReadHotkey, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(NextVoiceHotkey, StopHotkey, StringComparison.OrdinalIgnoreCase))
            {
                NextVoiceHotkey = "Ctrl+Shift+L";
            }
        }

        UiLanguage = LanguageCatalog.IsSupported(UiLanguage) ? UiLanguage : "system";
        ThemeMode = ThemeModes.Normalize(ThemeMode);
        SelectedVoice = Truncate(SelectedVoice, 300);

        var voiceByCulture = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (VoiceByCulture != null)
        {
            foreach (var pair in VoiceByCulture.Take(64))
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Key.Length > 32 ||
                    string.IsNullOrWhiteSpace(pair.Value) || pair.Value.Length > 300)
                {
                    continue;
                }

                voiceByCulture[pair.Key.Trim()] = pair.Value.Trim();
            }
        }

        VoiceByCulture = voiceByCulture;

        var profiles = new Dictionary<string, ReadingProfile>(StringComparer.OrdinalIgnoreCase);
        if (Profiles != null)
        {
            foreach (var pair in Profiles.Take(64))
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Key.Length > 32)
                {
                    continue;
                }

                var culture = pair.Key.Trim();
                var value = pair.Value ?? new ReadingProfile();
                profiles[culture] = new ReadingProfile
                {
                    Rate = Clamp(value.Rate, -10, 10),
                    Pitch = Clamp(value.Pitch, -10, 10),
                    Volume = Clamp(value.Volume, 0, 100)
                };
            }
        }

        Profiles = profiles;

        if (!DateTime.TryParse(LastUpdateCheckUtc, out _))
        {
            LastUpdateCheckUtc = string.Empty;
        }

        return this;
    }

    public ReadingProfile GetProfile(string cultureName)
    {
        var key = string.IsNullOrWhiteSpace(cultureName) ? "en-US" : cultureName;
        if (Profiles.TryGetValue(key, out var profile))
        {
            return profile;
        }

        profile = new ReadingProfile();
        Profiles[key] = profile;
        return profile;
    }

    public void SetProfile(string cultureName, int rate, int pitch, int volume)
    {
        var key = string.IsNullOrWhiteSpace(cultureName) ? "en-US" : cultureName;
        Profiles[key] = new ReadingProfile
        {
            Rate = Clamp(rate, -10, 10),
            Pitch = Clamp(pitch, -10, 10),
            Volume = Clamp(volume, 0, 100)
        };
    }

    public string GetVoiceForCulture(string cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName))
        {
            return string.Empty;
        }

        return VoiceByCulture.TryGetValue(cultureName, out var name) ? name : string.Empty;
    }

    public void SetVoiceForCulture(string cultureName, string voiceName)
    {
        if (string.IsNullOrWhiteSpace(cultureName) || string.IsNullOrWhiteSpace(voiceName))
        {
            return;
        }

        VoiceByCulture[cultureName] = voiceName;
    }

    private static string NormalizeHotkey(string value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : Truncate(value.Trim(), 64);

    private static string Truncate(string value, int max) =>
        string.IsNullOrEmpty(value) ? string.Empty : (value.Length <= max ? value : value.Substring(0, max));

    internal static int Clamp(int value, int min, int max) => Math.Max(min, Math.Min(max, value));
}

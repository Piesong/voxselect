using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Input;
using VoxSelect.Core;
using VoxSelect.Services;

namespace VoxSelect.Tests;

internal static class Program
{
    private static int _passed;
    private static readonly List<string> Failures = new();

    [STAThread]
    private static int Main()
    {
        Run("Hotkey round-trip", HotkeyRoundTrip);
        Run("Hotkey validation", HotkeyValidation);
        Run("Language catalog", LanguageCatalogTests);
        Run("Settings normalization", SettingsNormalization);
        Run("Settings persistence", SettingsPersistence);
        Run("Corrupt settings recovery", CorruptSettingsRecovery);
        Run("SSML escaping", SsmlEscaping);
        Run("SSML chunking", SsmlChunking);
        Run("Version comparison", VersionComparison);
        Run("Release manifest signature", ReleaseManifestSignature);
        Run("Localization key parity", LocalizationKeyParity);
        Run("Localization JSON parses", LocalizationJsonParses);

        Console.WriteLine();
        Console.WriteLine($"Passed: {_passed}; Failed: {Failures.Count}");
        foreach (var failure in Failures)
        {
            Console.WriteLine("FAIL: " + failure);
        }

        return Failures.Count == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine("PASS  " + name);
        }
        catch (Exception ex)
        {
            Failures.Add(name + ": " + ex.Message);
            Console.WriteLine("FAIL  " + name + " — " + ex.Message);
        }
    }

    private static void HotkeyRoundTrip()
    {
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+S", out var gesture), "Ctrl+Alt+S should parse.");
        Assert.Equal("Ctrl+Alt+S", gesture!.ToStorageString(), "Round-trip formatting");
        Assert.True(gesture.Modifiers.HasFlag(ModifierKeys.Control), "Control flag");
        Assert.True(gesture.Modifiers.HasFlag(ModifierKeys.Alt), "Alt flag");
        Assert.Equal(Key.S, gesture.Key, "Key");

        Assert.True(HotkeyGesture.TryParse("shift+win+f8", out var function), "Function key should parse.");
        Assert.Equal("Shift+Win+F8", function!.ToStorageString(), "Function formatting");
        Assert.True(HotkeyGesture.TryParse("F9", out _), "Bare function key should be allowed.");
    }

    private static void HotkeyValidation()
    {
        Assert.False(HotkeyGesture.TryParse("S", out _), "Bare letter must be rejected.");
        Assert.False(HotkeyGesture.TryParse("Ctrl+Alt", out _), "Modifier-only must be rejected.");
        Assert.False(HotkeyGesture.TryParse("", out _), "Empty must be rejected.");
        Assert.True(HotkeyGesture.TryParse("Ctrl+Shift+R", out var a), "Valid combo");
        Assert.True(HotkeyGesture.TryParse("Control+Shift+R", out var b), "Alias combo");
        Assert.True(a!.Equals(b), "Aliases should be equivalent");
    }

    private static void LanguageCatalogTests()
    {
        Assert.Equal(10, LanguageCatalog.All.Count, "Ten supported UI languages");
        Assert.True(LanguageCatalog.IsSupported("system"), "System is supported");
        Assert.True(LanguageCatalog.IsSupported("ja-JP"), "Japanese is supported");
        Assert.True(LanguageCatalog.IsSupported("ar-SA"), "Arabic is supported");
        Assert.False(LanguageCatalog.IsSupported("xx-XX"), "Unknown language rejected");
        Assert.Equal("zh-TW", LocalizationService.Resolve("zh-TW"), "Traditional Chinese exact");
        Assert.Equal("ja-JP", LocalizationService.Resolve("ja-JP"), "Japanese exact");
        Assert.Equal("ar-SA", LocalizationService.Resolve("ar-SA"), "Arabic exact");
        Assert.Equal("dark", ThemeModes.Normalize("DARK"), "Dark theme normalized");
        Assert.Equal("light", ThemeModes.Normalize("light"), "Light theme normalized");
        Assert.Equal("system", ThemeModes.Normalize("not-a-theme"), "Unknown theme falls back to system");
    }

    private static void SettingsNormalization()
    {
        var settings = new AppSettings
        {
            ReadHotkey = "garbage",
            StopHotkey = "garbage",
            NextVoiceHotkey = "garbage",
            UiLanguage = "xx-XX",
            ThemeMode = "neon",
            SelectedVoice = new string('x', 500),
            Profiles = new Dictionary<string, ReadingProfile>
            {
                ["en-US"] = new() { Rate = 99, Pitch = -99, Volume = 500 },
                ["zh-CN"] = new() { Rate = -4, Pitch = 3, Volume = 80 }
            }
        }.Normalize();

        Assert.Equal(10, settings.Profiles["en-US"].Rate, "Rate clamps high");
        Assert.Equal(-10, settings.Profiles["en-US"].Pitch, "Pitch clamps low");
        Assert.Equal(100, settings.Profiles["en-US"].Volume, "Volume clamps high");
        Assert.Equal(-4, settings.Profiles["zh-CN"].Rate, "Chinese profile preserved");
        Assert.True(settings.ReadHotkey.Length <= 64, "Hotkey bounded");
        Assert.True(settings.SelectedVoice.Length <= 300, "Voice bounded");
        Assert.Equal("system", settings.UiLanguage, "Unknown UI language falls back to system");
        Assert.Equal("system", settings.ThemeMode, "Unknown theme falls back to system");
        Assert.False(string.Equals(settings.ReadHotkey, settings.StopHotkey, StringComparison.OrdinalIgnoreCase),
            "Read and stop differ");
        Assert.False(string.Equals(settings.ReadHotkey, settings.NextVoiceHotkey, StringComparison.OrdinalIgnoreCase),
            "Read and next-voice differ");

        settings.SetVoiceForCulture("zh-TW", "Microsoft Yating Desktop");
        Assert.Equal("Microsoft Yating Desktop", settings.GetVoiceForCulture("zh-TW"), "Voice memory");
    }

    private static void SettingsPersistence()
    {
        var directory = Path.Combine(Path.GetTempPath(), "VoxSelect-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "settings.json");
            var log = new MemoryLog();
            var service = new SettingsService(path, log);
            var settings = new AppSettings { AutoCheckUpdates = false, ThemeMode = "dark" }.Normalize();
            settings.SetProfile("zh-CN", 3, -2, 70);
            settings.ReadHotkey = "Ctrl+Shift+R";
            settings.SetVoiceForCulture("zh-TW", "Microsoft Yating Desktop");
            Assert.True(service.Save(settings), "Save should succeed");
            Assert.True(File.Exists(path), "File exists");

            var loaded = service.Load();
            Assert.Equal("Ctrl+Shift+R", loaded.ReadHotkey, "Hotkey restored");
            Assert.Equal(3, loaded.Profiles["zh-CN"].Rate, "Chinese rate restored");
            Assert.Equal(-2, loaded.Profiles["zh-CN"].Pitch, "Chinese pitch restored");
            Assert.Equal("Microsoft Yating Desktop", loaded.GetVoiceForCulture("zh-TW"), "Voice memory restored");
            Assert.Equal("dark", loaded.ThemeMode, "Theme restored");
            Assert.False(loaded.AutoCheckUpdates, "Bool restored");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void CorruptSettingsRecovery()
    {
        var directory = Path.Combine(Path.GetTempPath(), "VoxSelect-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "settings.json");
            var log = new MemoryLog();
            var service = new SettingsService(path, log);
            File.WriteAllText(path, "{ not valid json");
            var loaded = service.Load();
            Assert.True(loaded != null, "Defaults returned");
            Assert.True(Directory.GetFiles(directory, "settings.json.corrupt-*").Length == 1, "Corrupt file quarantined");
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static void SsmlEscaping()
    {
        var text = "<script>alert('x')</script> & \"quoted\"";
        var ssml = SsmlBuilder.Build(text, "en-US", 10);
        Assert.False(ssml.Contains("<script>"), "Raw tag must be escaped");
        Assert.True(ssml.Contains("&lt;script&gt;"), "Escaped tag present");
        Assert.True(ssml.Contains("<prosody pitch=\"+50%\">"), "Pitch markup present");
        Assert.True(ssml.Contains("xml:lang=\"en-US\""), "Language present");

        var markup = SsmlBuilder.BuildMarkup("Hello", -2);
        Assert.True(markup.Contains("<prosody pitch=\"-10%\">"), "Negative pitch formatting");
        Assert.False(markup.Contains("<speak"), "Fragment must not contain speak");
    }

    private static void SsmlChunking()
    {
        var text = string.Join(" ", Enumerable.Repeat("This is a chunking test sentence.", 400));
        var chunks = SsmlBuilder.BuildChunks(text, "en-US", 0);
        Assert.True(chunks.Count > 1, "Long text should be split");
        Assert.True(chunks.All(c => c.Length < 5000), "Chunks bounded");
        var combined = string.Concat(chunks.Select(c => System.Text.RegularExpressions.Regex.Replace(c, "<[^>]+>", "")));
        Assert.True(combined.Contains("chunking test sentence"), "Content preserved");
    }

    private static void VersionComparison()
    {
        Assert.True(VersionComparer.IsNewer("1.0.0", "v1.0.1"), "Patch newer");
        Assert.True(VersionComparer.IsNewer("1.0.0", "1.1.0"), "Minor newer");
        Assert.False(VersionComparer.IsNewer("1.0.0", "v1.0.0"), "Same version");
        Assert.False(VersionComparer.IsNewer("1.0.0", "1.0.0-beta"), "Prerelease not newer");
        Assert.False(VersionComparer.IsNewer("bad", "1.0.1"), "Invalid current");
    }

    private static void LocalizationKeyParity()
    {
        var root = FindRepositoryRoot();
        var directory = Path.Combine(root, "src", "VoxSelect", "Assets", "Localization");
        var en = ReadJson(Path.Combine(directory, "en-US.json"));
        Assert.True(en.Count >= 150, "English table has content");
        foreach (var path in Directory.GetFiles(directory, "*.json"))
        {
            var table = ReadJson(path);
            var language = Path.GetFileNameWithoutExtension(path);
            var missing = en.Keys.Except(table.Keys, StringComparer.OrdinalIgnoreCase).ToList();
            var extra = table.Keys.Except(en.Keys, StringComparer.OrdinalIgnoreCase).ToList();
            Assert.Equal(0, missing.Count, language + " missing keys: " + string.Join(", ", missing.Take(5)));
            Assert.Equal(0, extra.Count, language + " extra keys: " + string.Join(", ", extra.Take(5)));
        }
    }

    private static void LocalizationJsonParses()
    {
        var root = FindRepositoryRoot();
        var directory = Path.Combine(root, "src", "VoxSelect", "Assets", "Localization");
        foreach (var language in new[]
                 {
                     "en-US", "zh-CN", "zh-TW", "ja-JP", "de-DE",
                     "es-ES", "fr-FR", "pl-PL", "cs-CZ", "ar-SA"
                 })
        {
            var table = ReadJson(Path.Combine(directory, language + ".json"));
            Assert.True(table.ContainsKey("L.Nav.General"), language + " has nav key");
            Assert.True(table.ContainsKey("L.Status.Ready"), language + " has status key");
            Assert.True(table.ContainsKey("L.Credits.Title"), language + " has credits key");
            Assert.True(table.ContainsKey("L.General.Theme.Dark"), language + " has theme key");
            Assert.True(table.ContainsKey("L.Reading.Voice.Manage"), language + " has manage voices key");
            Assert.True(table.ContainsKey("L.VoiceManager.Narrator.Desc"), language + " has Narrator note");
            Assert.True(table.ContainsKey("L.Tray.NextVoice"), language + " has tray voice key");
            Assert.True(table.ContainsKey("L.Shortcuts.Next.Title"), language + " has language switch key");
            Assert.True(table.ContainsKey("L.Language.System"), language + " has system language key");
        }
    }

    private static void ReleaseManifestSignature()
    {
        using var rsa = new RSACryptoServiceProvider(2048);
        rsa.PersistKeyInCsp = false;
        var publicXml = rsa.ToXmlString(false);
        var bytes = Encoding.UTF8.GetBytes("{\"version\":\"1.1.0\"}");
        var signature = rsa.SignData(bytes, CryptoConfig.MapNameToOID("SHA256"));
        Assert.True(ReleaseManifestVerifier.Verify(bytes, signature, publicXml), "Valid signature");
        bytes[0] ^= 0x01;
        Assert.False(ReleaseManifestVerifier.Verify(bytes, signature, publicXml), "Tampered manifest rejected");
    }

    private static Dictionary<string, string> ReadJson(string path)
    {
        var serializer = new JavaScriptSerializer { MaxJsonLength = 2 * 1024 * 1024 };
        return serializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path))
               ?? new Dictionary<string, string>();
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "VoxSelect.sln")))
        {
            directory = directory.Parent;
        }

        if (directory == null)
        {
            throw new InvalidOperationException("Could not locate the repository root.");
        }

        return directory.FullName;
    }

    private sealed class MemoryLog : ILogService
    {
        public string LogDirectory => Path.GetTempPath();
        public void Info(string message) { }
        public void Warn(string message, Exception? exception = null) { }
        public void Error(string message, Exception? exception = null) { }
        public void Flush() { }
    }

    private static class Assert
    {
        public static void True(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        public static void False(bool condition, string message) => True(!condition, message);

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{message} (expected {expected}, actual {actual})");
            }
        }
    }
}

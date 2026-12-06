using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Threading;
using Microsoft.Win32;
using VoxSelect.Core;
using VoxSelect.Services;

namespace VoxSelect.ViewModels;

public enum SettingsPage
{
    General,
    Reading,
    Shortcuts,
    Updates,
    About,
    Credits
}

public sealed class NavItem : ObservableObject
{
    private readonly LocalizationService _loc;

    public NavItem(LocalizationService loc, SettingsPage page, string glyph, string labelKey)
    {
        _loc = loc;
        Page = page;
        Glyph = glyph;
        LabelKey = labelKey;
    }

    public SettingsPage Page { get; }
    public string Glyph { get; }
    public string LabelKey { get; }
    public string Label => _loc.Get(LabelKey);

    public void Refresh() => OnPropertyChanged(nameof(Label));
}

public sealed class CreditDisplayItem
{
    public CreditDisplayItem(string name, string role, string? url)
    {
        Name = name;
        Role = role;
        Url = url;
    }

    public string Name { get; }
    public string Role { get; }
    public string? Url { get; }
    public bool HasUrl => !string.IsNullOrWhiteSpace(Url);
}

/// <summary>
/// Presentation state and commands. Platform services are injected so the window stays thin.
/// </summary>
public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly AppSettings _settings;
    private readonly SettingsService _settingsService;
    private readonly ITtsService _tts;
    private readonly HotkeyService _hotkeys;
    private readonly IStartupService _startup;
    private readonly LocalizationService _loc;
    private readonly UpdateService _updates;
    private readonly DiagnosticsService _diagnostics;
    private readonly ShellService _shell;
    private readonly ILogService _log;
    private readonly string _executablePath;
    private readonly Func<Task> _readSelection;
    private readonly Func<Task> _readClipboard;
    private readonly Action _stop;
    private readonly Action _exit;
    private readonly DispatcherTimer _saveTimer;
    private readonly ObservableCollection<VoiceOption> _voices = new();
    private readonly ObservableCollection<CreditDisplayItem> _contributors = new();
    private readonly ObservableCollection<CreditDisplayItem> _sponsors = new();

    private bool _runAtStartup;
    private bool _isSpeaking;
    private bool _isCheckingUpdate;
    private bool _isUpdateAvailable;
    private string _statusText;
    private string _updateStatusText = string.Empty;
    private string _updateTitle = string.Empty;
    private string _updateBody = string.Empty;
    private string _updateUrl = string.Empty;
    private string _lastCheckedText = string.Empty;
    private UpdateInfo? _latestUpdate;
    private VoiceOption? _selectedVoice;
    private NavItem? _selectedNavItem;
    private SettingsPage _selectedPage = SettingsPage.General;

    public MainViewModel(
        AppSettings settings,
        SettingsService settingsService,
        ITtsService tts,
        HotkeyService hotkeys,
        IStartupService startup,
        LocalizationService loc,
        UpdateService updates,
        DiagnosticsService diagnostics,
        ShellService shell,
        ILogService log,
        string executablePath,
        Func<Task> readSelection,
        Func<Task> readClipboard,
        Action stop,
        Action exit)
    {
        _settings = settings;
        _settingsService = settingsService;
        _tts = tts;
        _hotkeys = hotkeys;
        _startup = startup;
        _loc = loc;
        _updates = updates;
        _diagnostics = diagnostics;
        _shell = shell;
        _log = log;
        _executablePath = executablePath;
        _readSelection = readSelection;
        _readClipboard = readClipboard;
        _stop = stop;
        _exit = exit;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(550) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            _settingsService.Save(_settings);
        };

        NavItems = new ObservableCollection<NavItem>
        {
            new(_loc, SettingsPage.General, "\uE713", "L.Nav.General"),
            new(_loc, SettingsPage.Reading, "\uE767", "L.Nav.Reading"),
            new(_loc, SettingsPage.Shortcuts, "\uE765", "L.Nav.Shortcuts"),
            new(_loc, SettingsPage.Updates, "\uE777", "L.Nav.Updates"),
            new(_loc, SettingsPage.About, "\uE946", "L.Nav.About"),
            new(_loc, SettingsPage.Credits, "\uE77B", "L.Nav.Credits")
        };
        _selectedNavItem = NavItems[0];
        _statusText = _settings.Enabled ? _loc.Get("L.Status.Ready") : _loc.Get("L.Status.Disabled");
        _runAtStartup = _startup.IsEnabled(_executablePath);
        _settings.RunAtStartup = _runAtStartup;

        ReadSelectionCommand = new AsyncRelayCommand(_readSelection);
        ReadClipboardCommand = new AsyncRelayCommand(_readClipboard);
        NextVoiceCommand = new RelayCommand(NextVoice);
        StopCommand = new RelayCommand(_stop);
        TestVoiceCommand = new RelayCommand(TestVoice, () => HasVoices);
        RefreshVoicesCommand = new RelayCommand(RefreshVoices);
        CheckUpdatesCommand = new AsyncRelayCommand(() => CheckForUpdatesAsync(false));
        OpenUpdateCommand = new RelayCommand(OpenUpdate);
        OpenLogsCommand = new RelayCommand(OpenLogs);
        ExportDiagnosticsCommand = new RelayCommand(ExportDiagnostics);
        OpenGitHubCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl));
        OpenIssuesCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/issues"));
        OpenPrivacyCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/blob/main/docs/PRIVACY.md"));
        OpenLicenseCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/blob/main/LICENSE"));
        OpenThirdPartyCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/blob/main/THIRD-PARTY-NOTICES.md"));
        OpenContributorsCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/blob/main/CONTRIBUTORS.md"));
        OpenSponsorsCommand = new RelayCommand(() => OpenConfiguredUrl(Branding.GitHubUrl + "/blob/main/SPONSORS.md"));
        OpenCreditUrlCommand = new RelayCommand(parameter =>
        {
            if (parameter is string url)
            {
                OpenConfiguredUrl(url);
            }
        });
        NavigateCreditsCommand = new RelayCommand(() => NavigateTo(SettingsPage.Credits));
        DonateCommand = new RelayCommand(Donate);
        ExitCommand = new RelayCommand(_exit);

        _loc.LanguageChanged += OnLanguageChanged;
        RefreshVoices();
        RefreshCredits();
        UpdateLastCheckedText();
        UpdateStatusText = _loc.Get("L.Updates.Idle");
    }

    public ObservableCollection<NavItem> NavItems { get; }
    public ObservableCollection<VoiceOption> Voices => _voices;
    public ObservableCollection<CreditDisplayItem> Contributors => _contributors;
    public ObservableCollection<CreditDisplayItem> Sponsors => _sponsors;
    public IReadOnlyList<LanguageOption> Languages => _loc.Languages;
    public bool HasVoices => _voices.Any(v => !v.IsInstallable);
    public bool HasVoiceChoices => _voices.Count > 0;
    public bool HasSponsors => _sponsors.Count > 0;
    public bool IsRightToLeft => _loc.IsRightToLeft;
    public string CurrentLanguageCode => _loc.CurrentLanguage;
    public string VersionLabel => Branding.VersionLabel;
    public string VersionText => _loc.Format("L.About.Version", Branding.Version);
    public bool IsRepositoryConfigured => Branding.IsRepositoryConfigured;
    public bool IsDonationConfigured => Branding.IsDonationConfigured;

    public AsyncRelayCommand ReadSelectionCommand { get; }
    public AsyncRelayCommand ReadClipboardCommand { get; }
    public RelayCommand NextVoiceCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand TestVoiceCommand { get; }
    public RelayCommand RefreshVoicesCommand { get; }
    public AsyncRelayCommand CheckUpdatesCommand { get; }
    public RelayCommand OpenUpdateCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand ExportDiagnosticsCommand { get; }
    public RelayCommand OpenGitHubCommand { get; }
    public RelayCommand OpenIssuesCommand { get; }
    public RelayCommand OpenPrivacyCommand { get; }
    public RelayCommand OpenLicenseCommand { get; }
    public RelayCommand OpenThirdPartyCommand { get; }
    public RelayCommand OpenContributorsCommand { get; }
    public RelayCommand OpenSponsorsCommand { get; }
    public RelayCommand OpenCreditUrlCommand { get; }
    public RelayCommand NavigateCreditsCommand { get; }
    public RelayCommand DonateCommand { get; }
    public RelayCommand ExitCommand { get; }

    public SettingsPage SelectedPage
    {
        get => _selectedPage;
        set
        {
            if (!Set(ref _selectedPage, value))
            {
                return;
            }

            var match = NavItems.FirstOrDefault(n => n.Page == value);
            if (match != null && !ReferenceEquals(_selectedNavItem, match))
            {
                _selectedNavItem = match;
                OnPropertyChanged(nameof(SelectedNavItem));
            }
        }
    }

    public NavItem? SelectedNavItem
    {
        get => _selectedNavItem;
        set
        {
            if (!Set(ref _selectedNavItem, value) || value == null)
            {
                return;
            }

            SelectedPage = value.Page;
        }
    }

    public void NavigateTo(SettingsPage page)
    {
        SelectedPage = page;
        SelectedNavItem = NavItems.FirstOrDefault(n => n.Page == page);
    }

    public bool IsReadingEnabled
    {
        get => _settings.Enabled;
        set
        {
            if (_settings.Enabled == value)
            {
                return;
            }

            _settings.Enabled = value;
            OnPropertyChanged();
            if (!value && IsSpeaking)
            {
                _stop();
            }
            SetStatus(_loc.Get(value ? "L.Status.Ready" : "L.Status.Disabled"));
            ScheduleSave();
        }
    }

    public bool RunAtStartup
    {
        get => _runAtStartup;
        set
        {
            if (_runAtStartup == value)
            {
                return;
            }

            if (!_startup.SetEnabled(value, _executablePath, out var error))
            {
                SetStatus(error);
                OnPropertyChanged();
                return;
            }

            _runAtStartup = value;
            _settings.RunAtStartup = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool CloseToTray
    {
        get => _settings.CloseToTray;
        set
        {
            if (_settings.CloseToTray == value)
            {
                return;
            }

            _settings.CloseToTray = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool StartMinimized
    {
        get => _settings.StartMinimized;
        set
        {
            if (_settings.StartMinimized == value)
            {
                return;
            }

            _settings.StartMinimized = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool ClipboardFallback
    {
        get => _settings.ClipboardFallback;
        set
        {
            if (_settings.ClipboardFallback == value)
            {
                return;
            }

            _settings.ClipboardFallback = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public bool AutoCheckUpdates
    {
        get => _settings.AutoCheckUpdates;
        set
        {
            if (_settings.AutoCheckUpdates == value)
            {
                return;
            }

            _settings.AutoCheckUpdates = value;
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public string UiLanguage
    {
        get => _settings.UiLanguage;
        set
        {
            if (string.Equals(_settings.UiLanguage, value, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _settings.UiLanguage = value;
            _loc.Apply(value);
            OnPropertyChanged();
            ScheduleSave();
        }
    }

    public string ReadHotkey
    {
        get => _settings.ReadHotkey;
        set => SetHotkey(value, isRead: true);
    }

    public string StopHotkey
    {
        get => _settings.StopHotkey;
        set => SetHotkey(value, isRead: false);
    }

    public string NextVoiceHotkey
    {
        get => _settings.NextVoiceHotkey;
        set => SetHotkey(value, isRead: null);
    }

    public VoiceOption? SelectedVoice
    {
        get => _selectedVoice;
        set
        {
            if (value == null)
            {
                return;
            }

            if (value.IsInstallable)
            {
                OpenVoiceInstall(value);
                OnPropertyChanged(nameof(SelectedVoice));
                return;
            }

            if (_selectedVoice != null &&
                string.Equals(_selectedVoice.Name, value.Name, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _selectedVoice = value;
            _settings.SelectedVoice = value.Name;
            _settings.SetVoiceForCulture(value.CultureName, value.Name);
            if (!_tts.SelectVoice(value.Name))
            {
                SetStatus(_loc.Get("L.Dialog.VoiceMissing"));
            }
            ConfigureTts();
            OnPropertyChanged();
            OnPropertyChanged(nameof(ProfileHint));
            OnPropertyChanged(nameof(Rate));
            OnPropertyChanged(nameof(Pitch));
            OnPropertyChanged(nameof(Volume));
            ScheduleSave();
        }
    }

    public double Rate
    {
        get => CurrentProfile.Rate;
        set => SetProfileValue((int)Math.Round(value), null, null);
    }

    public double Pitch
    {
        get => CurrentProfile.Pitch;
        set => SetProfileValue(null, (int)Math.Round(value), null);
    }

    public double Volume
    {
        get => CurrentProfile.Volume;
        set => SetProfileValue(null, null, (int)Math.Round(value));
    }

    public string ProfileHint
    {
        get
        {
            var culture = SelectedVoice?.CultureName ?? "en-US";
            var display = _loc.GetCultureDisplayName(culture);
            return _loc.Format("L.Reading.Profile", string.IsNullOrWhiteSpace(display) ? culture : display);
        }
    }

    public bool IsSpeaking
    {
        get => _isSpeaking;
        private set => Set(ref _isSpeaking, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => Set(ref _statusText, value);
    }

    public bool IsCheckingUpdate
    {
        get => _isCheckingUpdate;
        private set
        {
            if (Set(ref _isCheckingUpdate, value))
            {
                CheckUpdatesCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsUpdateAvailable
    {
        get => _isUpdateAvailable;
        private set => Set(ref _isUpdateAvailable, value);
    }

    public string UpdateStatusText
    {
        get => _updateStatusText;
        private set => Set(ref _updateStatusText, value);
    }

    public string UpdateTitle
    {
        get => _updateTitle;
        private set => Set(ref _updateTitle, value);
    }

    public string UpdateBody
    {
        get => _updateBody;
        private set => Set(ref _updateBody, value);
    }

    public string UpdateUrl
    {
        get => _updateUrl;
        private set => Set(ref _updateUrl, value);
    }

    public string LastCheckedText
    {
        get => _lastCheckedText;
        private set => Set(ref _lastCheckedText, value);
    }

    public ReadingProfile CurrentProfile => _settings.GetProfile(CurrentCulture);

    private string CurrentCulture => SelectedVoice?.CultureName ?? "en-US";

    public void SuspendHotkeys() => _hotkeys.UnregisterAll();

    public void ResumeHotkeys()
    {
        if (!_hotkeys.HasRegistrations)
        {
            RegisterHotkeys();
        }
    }

    public bool RegisterHotkeys()
    {
        var read = GetGesture(_settings.ReadHotkey, "Ctrl+Alt+S");
        var stop = GetGesture(_settings.StopHotkey, "Ctrl+Alt+X");
        var next = GetGesture(_settings.NextVoiceHotkey, "Ctrl+Alt+L");
        if (read.Equals(stop))
        {
            stop = HotkeyGesture.Parse("Ctrl+Alt+X");
        }
        if (next.Equals(read) || next.Equals(stop))
        {
            next = HotkeyGesture.Parse("Ctrl+Alt+L");
        }
        if (next.Equals(read) || next.Equals(stop))
        {
            next = HotkeyGesture.Parse("Ctrl+Shift+L");
        }

        if (_hotkeys.TryRegister(read, stop, next, out var error))
        {
            _settings.ReadHotkey = read.ToStorageString();
            _settings.StopHotkey = stop.ToStorageString();
            _settings.NextVoiceHotkey = next.ToStorageString();
            OnPropertyChanged(nameof(ReadHotkey));
            OnPropertyChanged(nameof(StopHotkey));
            OnPropertyChanged(nameof(NextVoiceHotkey));
            return true;
        }

        SetStatus(_loc.Format("L.Status.HotkeyUnavailable", error));
        return false;
    }

    public void SetStatus(string message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            StatusText = message;
        }
    }

    public void HandleTtsState(bool speaking, string? error)
    {
        IsSpeaking = speaking;
        if (speaking)
        {
            SetStatus(_loc.Get("L.Status.Reading"));
        }
        else if (!string.IsNullOrWhiteSpace(error))
        {
            SetStatus(_loc.Get("L.Status.Error"));
        }
        else
        {
            SetStatus(_loc.Get(IsReadingEnabled ? "L.Status.Ready" : "L.Status.Disabled"));
        }
    }

    public async Task CheckUpdatesOnStartupAsync()
    {
        if (!AutoCheckUpdates || !Branding.IsRepositoryConfigured)
        {
            return;
        }

        if (DateTime.TryParse(_settings.LastUpdateCheckUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var last) &&
            DateTime.UtcNow - last.ToUniversalTime() < TimeSpan.FromHours(24))
        {
            return;
        }

        await CheckForUpdatesAsync(automatic: true).ConfigureAwait(true);
    }

    public void SaveNow()
    {
        _saveTimer.Stop();
        _settingsService.Save(_settings);
    }

    public void RefreshLocalization()
    {
        foreach (var item in NavItems)
        {
            item.Refresh();
        }

        OnPropertyChanged(nameof(IsRightToLeft));
        OnPropertyChanged(nameof(CurrentLanguageCode));
        OnPropertyChanged(nameof(ProfileHint));
        OnPropertyChanged(nameof(LastCheckedText));
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(NextVoiceHotkey));
        RefreshCredits();
        UpdateLastCheckedText();
        UpdateVoiceLabels();
        if (IsCheckingUpdate)
        {
            UpdateStatusText = _loc.Get("L.Updates.Checking");
        }
        else if (_latestUpdate != null && IsUpdateAvailable)
        {
            UpdateTitle = _loc.Get("L.Updates.AvailableTitle");
            UpdateBody = BuildUpdateBody(_latestUpdate);
            UpdateStatusText = UpdateBody;
        }
        else
        {
            UpdateStatusText = _loc.Get("L.Updates.Idle");
        }

        if (!IsSpeaking)
        {
            SetStatus(_loc.Get(IsReadingEnabled ? "L.Status.Ready" : "L.Status.Disabled"));
        }
    }

    private void SetHotkey(string? value, bool? isRead)
    {
        var propertyName = isRead switch
        {
            true => nameof(ReadHotkey),
            false => nameof(StopHotkey),
            _ => nameof(NextVoiceHotkey)
        };

        if (!HotkeyGesture.TryParse(value, out var gesture) || gesture == null)
        {
            SetStatus(_loc.Get("L.Shortcuts.Invalid"));
            OnPropertyChanged(propertyName);
            return;
        }

        var read = GetGesture(_settings.ReadHotkey, "Ctrl+Alt+S");
        var stop = GetGesture(_settings.StopHotkey, "Ctrl+Alt+X");
        var next = GetGesture(_settings.NextVoiceHotkey, "Ctrl+Alt+L");
        if (isRead == true)
        {
            read = gesture;
        }
        else if (isRead == false)
        {
            stop = gesture;
        }
        else
        {
            next = gesture;
        }

        if (read.Equals(stop) || read.Equals(next) || stop.Equals(next))
        {
            SetStatus(_loc.Get("L.Shortcuts.Conflict"));
            OnPropertyChanged(propertyName);
            return;
        }

        if (!_hotkeys.TryRegister(read, stop, next, out var error))
        {
            SetStatus(_loc.Format("L.Shortcuts.RegisterFailed", gesture));
            OnPropertyChanged(propertyName);
            return;
        }

        _settings.ReadHotkey = read.ToStorageString();
        _settings.StopHotkey = stop.ToStorageString();
        _settings.NextVoiceHotkey = next.ToStorageString();
        OnPropertyChanged(nameof(ReadHotkey));
        OnPropertyChanged(nameof(StopHotkey));
        OnPropertyChanged(nameof(NextVoiceHotkey));
        SetStatus(_loc.Get("L.Shortcuts.Saved"));
        ScheduleSave();
    }

    private static HotkeyGesture GetGesture(string? text, string fallback) =>
        HotkeyGesture.TryParse(text, out var gesture) && gesture != null ? gesture : HotkeyGesture.Parse(fallback);

    private void SetProfileValue(int? rate, int? pitch, int? volume)
    {
        var current = CurrentProfile;
        var newRate = Math.Max(-10, Math.Min(10, rate ?? current.Rate));
        var newPitch = Math.Max(-10, Math.Min(10, pitch ?? current.Pitch));
        var newVolume = Math.Max(0, Math.Min(100, volume ?? current.Volume));
        if (newRate == current.Rate && newPitch == current.Pitch && newVolume == current.Volume)
        {
            return;
        }

        _settings.SetProfile(CurrentCulture, newRate, newPitch, newVolume);
        ConfigureTts();
        OnPropertyChanged(nameof(Rate));
        OnPropertyChanged(nameof(Pitch));
        OnPropertyChanged(nameof(Volume));
        ScheduleSave();
    }

    private void ConfigureTts() => _tts.Configure(CurrentProfile);

    private void RefreshVoices()
    {
        var saved = _settings.SelectedVoice;
        var installed = _tts.GetVoices().ToList();
        _voices.Clear();
        foreach (var option in installed)
        {
            _voices.Add(option);
        }

        var installedNames = new HashSet<string>(
            installed.Select(v => v.Name), StringComparer.OrdinalIgnoreCase);
        foreach (var descriptor in MicrosoftVoiceCatalog.All)
        {
            if (installedNames.Contains(descriptor.Name))
            {
                continue;
            }

            var label = _loc.Format("L.Reading.Voice.InstallFormat", descriptor.DisplayName, descriptor.CultureName);
            _voices.Add(new VoiceOption(
                "__install__:" + descriptor.CultureName + ":" + descriptor.Name,
                label,
                descriptor.CultureName,
                string.Empty,
                isInstallable: true,
                installName: descriptor.Name));
        }

        var preferredLanguage = _loc.CurrentLanguage;
        _selectedVoice = installed.FirstOrDefault(v =>
                            string.Equals(v.Name, saved, StringComparison.OrdinalIgnoreCase)) ??
                        installed.FirstOrDefault(v =>
                            string.Equals(v.CultureName, preferredLanguage, StringComparison.OrdinalIgnoreCase)) ??
                        installed.FirstOrDefault(v =>
                            v.CultureName.StartsWith(preferredLanguage.Substring(0, 2), StringComparison.OrdinalIgnoreCase)) ??
                        installed.FirstOrDefault();
        if (_selectedVoice != null)
        {
            _settings.SelectedVoice = _selectedVoice.Name;
            _settings.SetVoiceForCulture(_selectedVoice.CultureName, _selectedVoice.Name);
            _tts.SelectVoice(_selectedVoice.Name);
            ConfigureTts();
        }
        else
        {
            SetStatus(_loc.Get("L.Reading.Voice.Empty"));
        }

        OnPropertyChanged(nameof(Voices));
        OnPropertyChanged(nameof(SelectedVoice));
        OnPropertyChanged(nameof(HasVoices));
        OnPropertyChanged(nameof(HasVoiceChoices));
        OnPropertyChanged(nameof(ProfileHint));
        OnPropertyChanged(nameof(Rate));
        OnPropertyChanged(nameof(Pitch));
        OnPropertyChanged(nameof(Volume));
        TestVoiceCommand.RaiseCanExecuteChanged();
    }

    public void NextVoice()
    {
        var installed = _voices.Where(v => !v.IsInstallable).ToList();
        var cultures = installed
            .Select(v => v.CultureName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cultures.Count < 2)
        {
            SetStatus(_loc.Get("L.Status.NoMultipleVoices"));
            return;
        }

        var currentCulture = _selectedVoice?.CultureName ?? cultures[0];
        var index = cultures.FindIndex(c => string.Equals(c, currentCulture, StringComparison.OrdinalIgnoreCase));
        var nextCulture = cultures[(index + 1 + cultures.Count) % cultures.Count];
        var remembered = _settings.GetVoiceForCulture(nextCulture);
        var nextVoice = installed.FirstOrDefault(v =>
                            string.Equals(v.Name, remembered, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(v.CultureName, nextCulture, StringComparison.OrdinalIgnoreCase)) ??
                        installed.FirstOrDefault(v =>
                            string.Equals(v.CultureName, nextCulture, StringComparison.OrdinalIgnoreCase));
        if (nextVoice == null)
        {
            return;
        }

        SelectedVoice = nextVoice;
        SetStatus(_loc.Format("L.Status.VoiceSwitched", nextVoice.Label));
    }

    private void OpenVoiceInstall(VoiceOption option)
    {
        if (!_shell.OpenWindowsSettings("speech", out var error))
        {
            SetStatus(_loc.Format("L.Dialog.OpenFailed", error));
            return;
        }

        SetStatus(_loc.Format("L.Reading.Voice.InstallOpened", option.DisplayName));
    }

    private void TestVoice()
    {
        if (_selectedVoice == null)
        {
            SetStatus(_loc.Get("L.Reading.Voice.Empty"));
            return;
        }

        _tts.Stop();
        _tts.SelectVoice(_selectedVoice.Name);
        ConfigureTts();
        if (!_tts.Speak(_loc.Get("L.Reading.TestText")))
        {
            SetStatus(_loc.Get("L.Status.Error"));
        }
    }

    private void RefreshCredits()
    {
        _contributors.Clear();
        foreach (var entry in Credits.Contributors)
        {
            _contributors.Add(new CreditDisplayItem(
                entry.Name,
                _loc.Get(entry.RoleKey),
                entry.Url));
        }

        _sponsors.Clear();
        foreach (var entry in Credits.Sponsors)
        {
            _sponsors.Add(new CreditDisplayItem(
                entry.Name,
                _loc.Get(entry.RoleKey),
                entry.Url));
        }

        OnPropertyChanged(nameof(Contributors));
        OnPropertyChanged(nameof(Sponsors));
        OnPropertyChanged(nameof(HasSponsors));
    }

    private async Task CheckForUpdatesAsync(bool automatic)
    {
        if (IsCheckingUpdate)
        {
            return;
        }

        if (!Branding.IsRepositoryConfigured)
        {
            UpdateStatusText = _loc.Get("L.Updates.NotConfigured");
            return;
        }

        IsCheckingUpdate = true;
        if (!automatic)
        {
            UpdateStatusText = _loc.Get("L.Updates.Checking");
        }

        try
        {
            var result = await _updates.CheckAsync(System.Threading.CancellationToken.None).ConfigureAwait(true);
            _settings.LastUpdateCheckUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            ScheduleSave();
            UpdateLastCheckedText();

            switch (result.Status)
            {
                case UpdateCheckStatus.NotConfigured:
                    UpdateStatusText = _loc.Get("L.Updates.NotConfigured");
                    IsUpdateAvailable = false;
                    break;
                case UpdateCheckStatus.UpToDate:
                    UpdateStatusText = _loc.Get("L.Updates.UpToDate");
                    IsUpdateAvailable = false;
                    break;
                case UpdateCheckStatus.UpdateAvailable when result.Update != null:
                    _latestUpdate = result.Update;
                    IsUpdateAvailable = true;
                    UpdateTitle = _loc.Get("L.Updates.AvailableTitle");
                    UpdateBody = BuildUpdateBody(result.Update);
                    UpdateUrl = result.Update.ReleaseUrl;
                    UpdateStatusText = UpdateBody;
                    _log.Info("Update availability result: manifestVerified=" + result.Update.ManifestVerified +
                              "; manifestError=" + (result.Update.ManifestError ?? "none"));
                    break;
                default:
                    UpdateStatusText = _loc.Format("L.Updates.Failed",
                        result.Error ?? _loc.Get("L.Status.Error"));
                    IsUpdateAvailable = false;
                    break;
            }
        }
        catch (Exception ex)
        {
            _log.Warn("Unexpected update check failure.", ex);
            UpdateStatusText = _loc.Format("L.Updates.Failed", _loc.Get("L.Status.Error"));
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    private string BuildUpdateBody(UpdateInfo update) =>
        _loc.Format("L.Updates.AvailableBody", update.Version) +
        (update.ManifestVerified ? "  [SHA-256 verified]" : string.Empty);

    private void OpenUpdate()
    {
        if (_latestUpdate == null)
        {
            return;
        }

        if (!_shell.OpenHttps(_latestUpdate.ReleaseUrl, out var error))
        {
            SetStatus(_loc.Format("L.Dialog.OpenFailed", error));
        }
    }

    private void OpenLogs()
    {
        if (!_shell.OpenFolder(_log.LogDirectory, out var error))
        {
            SetStatus(_loc.Format("L.Dialog.OpenFailed", error));
        }
    }

    private void ExportDiagnostics()
    {
        var dialog = new SaveFileDialog
        {
            Title = _loc.Get("L.Dialog.ExportTitle"),
            Filter = _loc.Get("L.Dialog.ExportFilter"),
            FileName = $"VoxSelect-diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.zip",
            AddExtension = true,
            DefaultExt = ".zip"
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _diagnostics.CreateArchive(dialog.FileName);
            SetStatus(_loc.Get("L.Status.DiagnosticsExported"));
        }
        catch (Exception ex)
        {
            SetStatus(_loc.Format("L.Dialog.ExportFailed", ex.Message));
        }
    }

    private void OpenConfiguredUrl(string url)
    {
        if (!Branding.IsRepositoryConfigured)
        {
            SetStatus(_loc.Get("L.Common.NotConfigured"));
            return;
        }

        if (!_shell.OpenHttps(url, out var error))
        {
            SetStatus(_loc.Format("L.Dialog.OpenFailed", error));
        }
    }

    private void Donate()
    {
        if (!Branding.IsDonationConfigured)
        {
            SetStatus(_loc.Get("L.About.Donate.NotConfigured"));
            return;
        }

        if (!_shell.OpenHttps(Branding.DonateUrl, out var error))
        {
            SetStatus(_loc.Format("L.Dialog.OpenFailed", error));
        }
    }

    private void UpdateLastCheckedText()
    {
        if (string.IsNullOrWhiteSpace(_settings.LastUpdateCheckUtc) ||
            !DateTimeOffset.TryParse(_settings.LastUpdateCheckUtc, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var checkedAt))
        {
            LastCheckedText = _loc.Format("L.Updates.LastChecked", _loc.Get("L.Updates.Never"));
            return;
        }

        LastCheckedText = _loc.Format("L.Updates.LastChecked", _loc.FormatDate(checkedAt));
    }

    private void UpdateVoiceLabels()
    {
        foreach (var voice in _voices.Where(v => v.IsInstallable))
        {
            var descriptor = MicrosoftVoiceCatalog.All.FirstOrDefault(d =>
                string.Equals(d.Name, voice.InstallName, StringComparison.OrdinalIgnoreCase));
            if (descriptor != null)
            {
                voice.DisplayName = _loc.Format(
                    "L.Reading.Voice.InstallFormat",
                    descriptor.DisplayName,
                    descriptor.CultureName);
            }
        }
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => RefreshLocalization();

    private void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void Dispose()
    {
        _saveTimer.Stop();
        _loc.LanguageChanged -= OnLanguageChanged;
        _settingsService.Save(_settings);
    }
}

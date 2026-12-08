using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using VoxSelect.Core;
using VoxSelect.Services;
using VoxSelect.ViewModels;
using VoxSelect.Views;
using Forms = System.Windows.Forms;

namespace VoxSelect;

public partial class App : Application
{
    private SingleInstanceService? _singleInstance;
    private LogService? _log;
    private SettingsService? _settingsService;
    private AppSettings? _settings;
    private LocalizationService? _loc;
    private ThemeService? _theme;
    private SapiTtsService? _tts;
    private SelectionService? _selection;
    private HotkeyService? _hotkeys;
    private IStartupService? _startup;
    private ShellService? _shell;
    private UpdateService? _updates;
    private DiagnosticsService? _diagnostics;
    private MemoryTrimService? _memoryTrim;
    private TrayService? _tray;
    private MainViewModel? _viewModel;
    private SettingsWindow? _window;
    private bool _isExiting;
    private bool _trayHintShown;
    private bool _cleanedUp;

    public bool IsExiting => _isExiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _singleInstance = new SingleInstanceService("VoxSelect.SingleInstance");
        if (!_singleInstance.IsFirstInstance)
        {
            _singleInstance.SignalExistingInstance();
            _singleInstance.Dispose();
            Shutdown();
            return;
        }

        // MSIX startupTask cannot pass arguments. The package uses a second copy
        // named VoxSelectStartup.exe; detect it and apply --autostart.
        var processPath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName
            ?? System.Reflection.Assembly.GetEntryAssembly()?.Location
            ?? string.Empty;
        var isStartupCopy = string.Equals(
            Path.GetFileNameWithoutExtension(processPath),
            "VoxSelectStartup",
            StringComparison.OrdinalIgnoreCase);
        var args = isStartupCopy
            ? e.Args.Concat(new[] { "--autostart" }).ToArray()
            : e.Args;

        AppPaths.Initialize(args);
        _log = new LogService(AppPaths.LogDirectory);
        _log.WriteStartupBanner(AppPaths.IsPortable);
        InstallCrashHandlers();

        try
        {
            StartApplication(args);
        }
        catch (Exception ex)
        {
            _log.WriteCrash("Startup failure", ex);
            var message = _loc != null
                ? _loc.Format("L.Dialog.StartupFailed", ex.Message)
                : "VoxSelect could not start. " + ex.Message;
            MessageBox.Show(
                message + "\n\n" + (_loc?.Get("L.Dialog.LogHint") ?? "Details were written to the log.") +
                "\n" + _log.LogDirectory,
                _loc?.Get("L.Dialog.Error.Title") ?? "VoxSelect",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            ExitApplication();
        }
    }

    private void StartApplication(string[] args)
    {
        _settingsService = new SettingsService(AppPaths.SettingsFile, _log!);
        _settings = _settingsService.Load();

        _loc = new LocalizationService(_log);
        _loc.Initialize(_settings.UiLanguage);
        _loc.LanguageChanged += (_, _) =>
        {
            _tray?.RebuildMenu();
            UpdateTrayState();
        };

        _theme = new ThemeService(_log!);
        _theme.Initialize(_settings.ThemeMode);

        try
        {
            _tts = new SapiTtsService(_log!);
        }
        catch (Exception ex)
        {
            _log!.Error("Could not initialize the Windows Speech API.", ex);
            MessageBox.Show(
                "VoxSelect could not initialize Windows Speech.\n\n" +
                "Install a Windows speech voice in Settings → Time & language → Speech, then try again.\n\n" +
                ex.Message,
                "VoxSelect",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            ExitApplication();
            return;
        }

        _tts.StateChanged += OnTtsStateChanged;
        _selection = new SelectionService(_log!);
        _hotkeys = new HotkeyService(_log!);
        _hotkeys.ReadPressed += (_, _) => _ = SafeReadSelectionAsync();
        _hotkeys.StopPressed += (_, _) => _tts?.Stop();
        _hotkeys.NextVoicePressed += (_, _) => _viewModel?.NextVoice();
        _startup = PackagedStartupService.IsPackaged
            ? new PackagedStartupService(_log!)
            : new StartupService();
        _shell = new ShellService(_log!);
        _updates = new UpdateService(_log!);
        _diagnostics = new DiagnosticsService(_log!, AppPaths.SettingsFile);

        _viewModel = new MainViewModel(
            _settings,
            _settingsService,
            _tts,
            _hotkeys,
            _startup,
            _loc,
            _updates,
            _diagnostics,
            _shell,
            _theme,
            ShowVoiceManager,
            _log!,
            System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty,
            SafeReadSelectionAsync,
            SafeReadClipboardAsync,
            () => _tts?.Stop(),
            ExitApplication);

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.RegisterHotkeys();

        Forms.Application.EnableVisualStyles();
        _tray = new TrayService(_log!, _loc);
        _tray.ToggleEnabledRequested += (_, _) => _viewModel.IsReadingEnabled = !_viewModel.IsReadingEnabled;
        _tray.SpeakRequested += (_, _) => _ = SafeReadSelectionAsync();
        _tray.ReadClipboardRequested += (_, _) => _ = SafeReadClipboardAsync();
        _tray.NextVoiceRequested += (_, _) => _viewModel.NextVoice();
        _tray.ThemeModeRequested += mode => _viewModel.ThemeMode = mode;
        _tray.StopRequested += (_, _) => _tts?.Stop();
        _tray.SettingsRequested += (_, _) => ShowSettings();
        _tray.CheckUpdatesRequested += (_, _) =>
        {
            _viewModel.NavigateTo(SettingsPage.Updates);
            ShowSettings();
            _viewModel.CheckUpdatesCommand.Execute(null);
        };
        _tray.AboutRequested += (_, _) =>
        {
            _viewModel.NavigateTo(SettingsPage.About);
            ShowSettings();
        };
        _tray.DonateRequested += (_, _) => _viewModel.DonateCommand.Execute(null);
        _tray.ExitRequested += (_, _) => ExitApplication();
        _tray.UpdateState(_viewModel.IsReadingEnabled, false);
        _tray.UpdateTheme(_viewModel.ThemeMode);

        _memoryTrim = new MemoryTrimService(_log!, () =>
            !_isExiting && _viewModel != null && !_viewModel.IsSpeaking &&
            (_window == null || !_window.IsVisible || _window.WindowState == WindowState.Minimized));
        _memoryTrim.Start();

        _singleInstance!.ActivationRequested += (_, _) => Dispatcher.BeginInvoke(new Action(ShowSettings));
        _singleInstance.Listen();

        var quiet = AppPaths.HasArgument(args, "--minimized") ||
                    (AppPaths.HasArgument(args, "--autostart") && _settings.StartMinimized);
        if (!quiet)
        {
            ShowSettings();
        }
        else
        {
            _log!.Info("Started minimized in the notification area.");
        }

        _ = CheckUpdatesAtStartupAsync();
    }

    private async Task SafeReadSelectionAsync()
    {
        try
        {
            await ReadSelectionAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _log?.Error("Reading the selection failed.", ex);
            _viewModel?.SetStatus(_loc?.Get("L.Status.Error") ?? "Something went wrong");
        }
    }

    private async Task SafeReadClipboardAsync()
    {
        try
        {
            await ReadClipboardAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _log?.Error("Reading the clipboard failed.", ex);
            _viewModel?.SetStatus(_loc?.Get("L.Status.Error") ?? "Something went wrong");
        }
    }

    private Task ReadClipboardAsync()
    {
        if (_viewModel == null || _tts == null || _settings == null)
        {
            return Task.CompletedTask;
        }

        if (!_settings.Enabled)
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.Disabled"));
            return Task.CompletedTask;
        }

        string? text = null;
        try
        {
            if (Clipboard.ContainsText(TextDataFormat.UnicodeText))
            {
                text = Clipboard.GetText(TextDataFormat.UnicodeText);
            }
            else if (Clipboard.ContainsText())
            {
                text = Clipboard.GetText();
            }
        }
        catch (Exception ex)
        {
            _log?.Warn("Could not read clipboard text.", ex);
        }

        var sanitized = SsmlBuilder.Sanitize(text, SsmlBuilder.MaxTextLength);
        if (sanitized.Length == 0)
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.ClipboardEmpty"));
            return Task.CompletedTask;
        }

        _tts.Stop();
        if (_viewModel.SelectedVoice != null)
        {
            _tts.SelectVoice(_viewModel.SelectedVoice.Name);
        }
        _tts.Configure(_viewModel.CurrentProfile);
        if (!_tts.Speak(sanitized))
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.Error"));
        }

        return Task.CompletedTask;
    }

    private async Task ReadSelectionAsync()
    {
        if (_viewModel == null || _settings == null || _selection == null || _tts == null)
        {
            return;
        }

        if (!_settings.Enabled)
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.Disabled"));
            return;
        }

        var result = await _selection.ReadSelectedTextAsync(_settings.ClipboardFallback).ConfigureAwait(true);
        if (!result.HasText)
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.NoSelection"));
            _tray?.ShowBalloon(
                _loc.Get("L.Dialog.NoSelection.Title"),
                _loc.Format("L.Dialog.NoSelection.Body", _settings.ReadHotkey),
                Forms.ToolTipIcon.Info);
            return;
        }

        if (_tts.IsSpeaking)
        {
            _tts.Stop();
        }

        if (_viewModel.SelectedVoice != null)
        {
            _tts.SelectVoice(_viewModel.SelectedVoice.Name);
        }
        _tts.Configure(_viewModel.CurrentProfile);
        if (!_tts.Speak(result.Text))
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.Error"));
            _tray?.ShowBalloon(
                _loc.Get("L.Dialog.Error.Title"),
                _loc.Get("L.Dialog.LogHint"),
                Forms.ToolTipIcon.Warning);
        }
        else if (result.Truncated)
        {
            _viewModel.SetStatus(_loc!.Get("L.Status.SelectionTruncated"));
        }
    }

    private async Task CheckUpdatesAtStartupAsync()
    {
        try
        {
            await _viewModel!.CheckUpdatesOnStartupAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            _log?.Warn("Startup update check failed.", ex);
        }
    }

    private void OnTtsStateChanged(object? sender, TtsStateChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _viewModel?.HandleTtsState(e.IsSpeaking, e.Error);
            UpdateTrayState();
            if (!string.IsNullOrWhiteSpace(e.Error))
            {
                _tray?.ShowBalloon(_loc?.Get("L.Dialog.Error.Title") ?? "VoxSelect",
                    e.Error ?? _loc?.Get("L.Status.Error") ?? "Speech error",
                    Forms.ToolTipIcon.Warning);
            }
        }));
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsReadingEnabled) or nameof(MainViewModel.IsSpeaking) or
            nameof(MainViewModel.StatusText))
        {
            UpdateTrayState();
        }
        else if (e.PropertyName == nameof(MainViewModel.ThemeMode) && _viewModel != null)
        {
            _tray?.UpdateTheme(_viewModel.ThemeMode);
        }
    }

    private void UpdateTrayState()
    {
        if (_tray != null && _viewModel != null)
        {
            _tray.UpdateState(_viewModel.IsReadingEnabled, _viewModel.IsSpeaking);
        }
    }

    private void ShowSettings()
    {
        if (_isExiting)
        {
            return;
        }

        if (_window == null && _viewModel != null && _theme != null)
        {
            _window = new SettingsWindow(
                _viewModel,
                _theme,
                _log!,
                ExitApplication,
                ShowTrayHintOnce,
                () => _isExiting);

            _window.IsVisibleChanged += (_, visibility) =>
            {
                if (visibility.NewValue is false)
                {
                    _memoryTrim?.TrimNow("hidden");
                }
            };
            _window.StateChanged += (_, _) =>
            {
                if (_window.WindowState == WindowState.Minimized)
                {
                    _memoryTrim?.TrimNow("minimized");
                }
            };
        }

        _window?.ShowFromTray();
    }

    private void ShowVoiceManager()
    {
        if (_isExiting || _viewModel == null || _theme == null || _loc == null)
        {
            return;
        }

        var window = new VoiceManagerWindow(_viewModel, _theme, _loc);
        if (_window != null && _window.IsVisible)
        {
            window.Owner = _window;
        }
        window.ShowDialog();
    }

    private void ShowTrayHintOnce()
    {
        if (_trayHintShown)
        {
            return;
        }

        _trayHintShown = true;
        _tray?.ShowBalloon(
            _loc?.Get("L.Tray.CloseHint.Title") ?? "VoxSelect",
            _loc?.Get("L.Tray.CloseHint.Body") ?? "VoxSelect is still running in the notification area.",
            Forms.ToolTipIcon.Info);
    }

    private void ExitApplication()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        Cleanup();
        try
        {
            _window?.Close();
        }
        catch
        {
            // Ignore window teardown errors.
        }

        Shutdown();
    }

    private void Cleanup()
    {
        if (_cleanedUp)
        {
            return;
        }

        _cleanedUp = true;
        try
        {
            _viewModel?.SaveNow();
            _viewModel?.Dispose();
        }
        catch (Exception ex)
        {
            _log?.Warn("Could not save settings during shutdown.", ex);
        }

        try
        {
            _memoryTrim?.Dispose();
            _hotkeys?.Dispose();
            _tray?.Dispose();
            _tts?.Stop();
            _tts?.Dispose();
            _theme?.Dispose();
            _updates?.Dispose();
            _singleInstance?.Dispose();
        }
        catch (Exception ex)
        {
            _log?.Warn("A service failed during shutdown.", ex);
        }

        _log?.Info("VoxSelect stopped.");
        _log?.Flush();
        _log?.Dispose();
    }

    private void InstallCrashHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                _log?.WriteCrash("Unhandled AppDomain exception", exception);
                _log?.Flush();
            }
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _log?.Warn("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _log?.WriteCrash("Unhandled UI exception", e.Exception);
        e.Handled = true;
        try
        {
            MessageBox.Show(
                "VoxSelect hit an unexpected error and must close.\n\n" +
                (_log != null ? $"Details: {_log.LogDirectory}" : string.Empty),
                "VoxSelect",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch
        {
            // Ignore.
        }

        ExitApplication();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cleanup();
        base.OnExit(e);
    }
}

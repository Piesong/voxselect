using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using VoxSelect.Core;
using VoxSelect.Services;
using VoxSelect.ViewModels;

namespace VoxSelect.Views;

public partial class SettingsWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ThemeService _theme;
    private readonly ILogService _log;
    private readonly Action _requestExit;
    private readonly Action _showTrayHint;
    private readonly Func<bool> _isExiting;
    private bool _themeSubscribed;
    private bool _hiding;

    public SettingsWindow(
        MainViewModel viewModel,
        ThemeService theme,
        ILogService log,
        Action requestExit,
        Action showTrayHint,
        Func<bool> isExiting)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _theme = theme;
        _log = log;
        _requestExit = requestExit;
        _showTrayHint = showTrayHint;
        _isExiting = isExiting;
        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        ApplyLanguageDirection();

        var area = SystemParameters.WorkArea;
        Left = area.Left + Math.Max(0, (area.Width - Width) / 2);
        Top = area.Top + Math.Max(0, (area.Height - Height) / 2);

        Loaded += (_, _) => CenterOnWorkArea();
        SourceInitialized += (_, _) =>
        {
            _theme.ApplyWindowTheme(this);
            _theme.ThemeChanged += OnThemeChanged;
            _themeSubscribed = true;
        };
        Closed += (_, _) =>
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            if (_themeSubscribed)
            {
                _theme.ThemeChanged -= OnThemeChanged;
            }
        };
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsRightToLeft) or nameof(MainViewModel.CurrentLanguageCode))
        {
            ApplyLanguageDirection();
        }
    }

    private void ApplyLanguageDirection()
    {
        FlowDirection = _viewModel.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        try
        {
            Language = XmlLanguage.GetLanguage(_viewModel.CurrentLanguageCode);
        }
        catch (CultureNotFoundException)
        {
            Language = XmlLanguage.GetLanguage("en-US");
        }
    }

    public void ShowFromTray()
    {
        var wasHidden = !IsVisible;
        if (wasHidden)
        {
            Opacity = 0;
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            // Let DWM/WPF run the native restore transition.
            WindowState = WindowState.Normal;
        }

        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
        {
            NativeMethods.SetForegroundWindow(handle);
        }

        Activate();
        Focus();

        if (wasHidden)
        {
            BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => _theme.ApplyWindowTheme(this);

    private void CenterOnWorkArea()
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero ||
            !NativeMethods.GetWindowRect(handle, out var rect))
        {
            return;
        }

        var monitor = NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
        var info = new NativeMethods.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MONITORINFO)) };
        if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            return;
        }

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var workWidth = info.rcWork.Right - info.rcWork.Left;
        var workHeight = info.rcWork.Bottom - info.rcWork.Top;
        var x = info.rcWork.Left + Math.Max(0, (workWidth - width) / 2);
        var y = info.rcWork.Top + Math.Max(0, (workHeight - height) / 2);
        _log.Info($"Centering window: rect={rect.Left},{rect.Top},{rect.Right},{rect.Bottom}; " +
                  $"work={info.rcWork.Left},{info.rcWork.Top},{info.rcWork.Right},{info.rcWork.Bottom}; " +
                  $"target={x},{y}.");
        NativeMethods.SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0,
            NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate);
        if (NativeMethods.GetWindowRect(handle, out var after))
        {
            _log.Info($"Window after centering: {after.Left},{after.Top},{after.Right},{after.Bottom}.");
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            if (WindowState == WindowState.Maximized)
            {
                SystemCommands.RestoreWindow(this);
            }
            else
            {
                SystemCommands.MaximizeWindow(this);
            }
            return;
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // A drag can race with a state change; ignore.
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) =>
        SystemCommands.MinimizeWindow(this);

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void FadeOutAndHide()
    {
        if (_hiding || !IsVisible)
        {
            Hide();
            return;
        }

        _hiding = true;
        var animation = new DoubleAnimation(Opacity, 0, TimeSpan.FromMilliseconds(100))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        };
        animation.Completed += (_, _) =>
        {
            Hide();
            Opacity = 1;
            _hiding = false;
        };
        BeginAnimation(OpacityProperty, animation);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting() && _viewModel.CloseToTray)
        {
            e.Cancel = true;
            FadeOutAndHide();
            _showTrayHint();
            return;
        }

        if (!_isExiting())
        {
            e.Cancel = true;
            _requestExit();
            return;
        }

        base.OnClosing(e);
    }
}

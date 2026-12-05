using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using VoxSelect.Core;

namespace VoxSelect.Controls;

public partial class HotkeyBox : UserControl
{
    public static readonly DependencyProperty HotkeyProperty = DependencyProperty.Register(
        nameof(Hotkey),
        typeof(string),
        typeof(HotkeyBox),
        new FrameworkPropertyMetadata(
            string.Empty,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnHotkeyChanged));

    private readonly DispatcherTimer _invalidTimer;
    private bool _capturing;

    public event EventHandler? CaptureStarted;
    public event EventHandler? CaptureEnded;

    public HotkeyBox()
    {
        InitializeComponent();
        _invalidTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.4) };
        _invalidTimer.Tick += (_, _) =>
        {
            _invalidTimer.Stop();
            InvalidText.Visibility = Visibility.Collapsed;
        };
        UpdateDisplay();
    }

    public string Hotkey
    {
        get => (string)GetValue(HotkeyProperty);
        set => SetValue(HotkeyProperty, value);
    }

    private static void OnHotkeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((HotkeyBox)d).UpdateDisplay();

    private void UpdateDisplay()
    {
        if (_capturing)
        {
            return;
        }

        var value = Hotkey;
        DisplayText.Text = string.IsNullOrWhiteSpace(value)
            ? (TryFindResource("L.Shortcuts.NotSet") as string ?? "Not set")
            : value;
        DisplayText.Visibility = Visibility.Visible;
        PromptText.Visibility = Visibility.Collapsed;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        StartCapture();
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (!_capturing)
        {
            StartCapture();
        }
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        if (_capturing)
        {
            EndCapture();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!_capturing)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;
        if (e.Key == Key.Escape)
        {
            EndCapture();
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (HotkeyGesture.IsModifierKey(key))
        {
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if (key is Key.ImeProcessed or Key.DeadCharProcessed or Key.None)
        {
            return;
        }

        var candidate = new HotkeyGesture(modifiers, key);
        if (!candidate.IsValid)
        {
            ShowInvalid();
            return;
        }

        SetCurrentValue(HotkeyProperty, candidate.ToStorageString());
        EndCapture();
        e.Handled = true;
    }

    private void StartCapture()
    {
        if (_capturing)
        {
            return;
        }

        _capturing = true;
        InvalidText.Visibility = Visibility.Collapsed;
        DisplayText.Visibility = Visibility.Collapsed;
        PromptText.Visibility = Visibility.Visible;
        Root.BorderBrush = (System.Windows.Media.Brush)FindResource("AccentBrush");
        Focus();
        Keyboard.Focus(this);
        CaptureStarted?.Invoke(this, EventArgs.Empty);
    }

    private void EndCapture()
    {
        if (!_capturing)
        {
            return;
        }

        _capturing = false;
        _invalidTimer.Stop();
        InvalidText.Visibility = Visibility.Collapsed;
        Root.BorderBrush = (System.Windows.Media.Brush)FindResource("ControlBorderBrush");
        UpdateDisplay();
        CaptureEnded?.Invoke(this, EventArgs.Empty);
    }

    private void ShowInvalid()
    {
        InvalidText.Visibility = Visibility.Visible;
        Root.BorderBrush = (System.Windows.Media.Brush)FindResource("DangerBrush");
        _invalidTimer.Stop();
        _invalidTimer.Start();
    }
}

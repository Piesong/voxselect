using System;
using System.Windows;
using VoxSelect.Services;
using VoxSelect.ViewModels;

namespace VoxSelect.Views;

public partial class VoiceManagerWindow : Window
{
    private readonly ThemeService _theme;

    public VoiceManagerWindow(
        MainViewModel viewModel,
        ThemeService theme,
        LocalizationService loc)
    {
        InitializeComponent();
        _theme = theme;
        DataContext = viewModel;
        FlowDirection = loc.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        SourceInitialized += (_, _) => _theme.ApplyWindowTheme(this);
        _theme.ThemeChanged += OnThemeChanged;
        Closed += (_, _) => _theme.ThemeChanged -= OnThemeChanged;
    }

    private void OnThemeChanged(object? sender, EventArgs e) => _theme.ApplyWindowTheme(this);

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

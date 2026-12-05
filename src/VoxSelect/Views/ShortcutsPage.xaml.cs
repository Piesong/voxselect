using System;
using System.Windows.Controls;
using VoxSelect.ViewModels;

namespace VoxSelect.Views;

public partial class ShortcutsPage : UserControl
{
    public ShortcutsPage()
    {
        InitializeComponent();
    }

    private void HotkeyBox_CaptureStarted(object sender, EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.SuspendHotkeys();
        }
    }

    private void HotkeyBox_CaptureEnded(object sender, EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.ResumeHotkeys();
        }
    }
}

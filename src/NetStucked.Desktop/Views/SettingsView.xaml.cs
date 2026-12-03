using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using NetStucked.Desktop.Behaviors;

namespace NetStucked.Desktop.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();
    private void ApplySize_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is { } window && DataContext is ViewModels.AppearanceViewModel vm)
            WindowWorkArea.ApplyPreset(window, vm.WindowPreset);
    }
    private void CopyDisplayInfo_Click(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not { } window) return;
        string info = WindowWorkArea.Describe(window);
        try { Clipboard.SetText(info); CopyStatus.Text = "Display info copied."; }
        catch (ExternalException) { CopyStatus.Text = info; }
    }
}

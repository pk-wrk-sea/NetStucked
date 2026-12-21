using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Input;
using Microsoft.Win32;
using NetStucked.Desktop.Behaviors;
using NetStucked.Desktop.ViewModels;

namespace NetStucked.Desktop;

public partial class MainWindow : Window
{
    private bool _closedAfterCleanup, _exitRequested, _closingInProgress;
    private Services.TrayService? _tray;
    private WindowState _lastVisibleState = WindowState.Normal;
    private WindowState _beforeHide = WindowState.Normal;

    public MainWindow()
    {
        InitializeComponent();
        Icon = Services.BrandAssets.Icon;
        Services.WindowBranding.Attach(this);
        Services.ThemeService.ApplyWindow(this);
        SourceInitialized += (_, _) =>
        {
            WindowWorkArea.Restore(this, (DataContext as MainViewModel)?.Ping.Store.Preferences.MainWindow);
            SystemEvents.DisplaySettingsChanged += DisplayChanged;
        };
        Closed += (_, _) => SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => WindowWorkArea.RefreshMinimum(this)));
        StateChanged += (_, _) =>
        {
            if (WindowState != WindowState.Minimized) _lastVisibleState = WindowState;
            UpdateWindowPresentation();
        };
        IsVisibleChanged += (_, _) => UpdateWindowPresentation();
        PreviewKeyDown += (_, e) =>
        {
            if (Keyboard.Modifiers is not (ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift)) || DataContext is not MainViewModel vm) return;
            if (e.Key is Key.OemPlus or Key.Add) vm.Appearance.ZoomInCommand.Execute(null);
            else if (e.Key is Key.OemMinus or Key.Subtract) vm.Appearance.ZoomOutCommand.Execute(null);
            else if (e.Key is Key.D0 or Key.NumPad0)
            {
                vm.Appearance.ResetZoomCommand.Execute(null);
                // Keep the existing focused-results reset alongside the app reset.
                for (DependencyObject? element = e.OriginalSource as DependencyObject; element is not null;
                    element = element is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(element) : LogicalTreeHelper.GetParent(element))
                    if (element is FrameworkElement region && ResultZoom.GetEnabled(region)) { ResultZoom.Adjust(region, 0); break; }
            }
            else return;
            e.Handled = true;
        };
        Closing += ClosingAsync;
    }

    private void Shell_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.SetNavigationWidth(e.NewSize.Width);
        ShellSubtitle.Visibility = DarkModeLabel.Visibility = e.NewSize.Width <= 640 ? Visibility.Collapsed : Visibility.Visible;
    }

    private void UpdateWindowPresentation() =>
        (DataContext as MainViewModel)?.SetWindowPresentationActive(IsVisible && WindowState != WindowState.Minimized);

    private void DisplayChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { if (IsVisible) WindowWorkArea.EnsureVisible(this); }));

    public void EnableTray(bool enabled)
    {
        if (enabled && _tray is null) _tray = new(this);
        else if (!enabled) { _tray?.Dispose(); _tray = null; }
    }

    public void RequestExit() { _exitRequested = true; Close(); }

    public void ExitFromTray()
    {
        if (_closingInProgress || !ConfirmActiveJobs()) return;
        RequestExit();
    }

    private bool ConfirmActiveJobs()
    {
        if (DataContext is not MainViewModel vm) return true;
        var active = new List<string>();
        if (vm.IsPingActive) active.Add("Live Ping");
        if (vm.IsTraceActive) active.Add("Traceroute");
        if (vm.HasRemoteJobs) active.Add("Remote SSH sessions");
        if (vm.IsPortActive) active.Add("Port Test");
        if (vm.Dns.IsRunning) active.Add("DNS Resolver");
        if (vm.Mac.IsRunning) active.Add("MAC Checker");
        if (active.Count == 0) return true;
        if (!IsVisible) RestoreFromTray();
        return MessageBox.Show(this, "Exiting will stop " + string.Join(", ", active) + ". Exit now?",
            "NetStucked", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public void RestoreFromTray()
    {
        if (_closingInProgress) return;
        bool hidden = !IsVisible;
        if (hidden) ShowActivated = true;
        Show();
        ShowInTaskbar = true;
        if (hidden || WindowState == WindowState.Minimized) WindowState = hidden ? _beforeHide : _lastVisibleState;
        if (hidden) WindowWorkArea.EnsureVisible(this);
        Activate();
    }

    private async void ClosingAsync(object? sender, CancelEventArgs e)
    {
        if (_closedAfterCleanup) return;
        e.Cancel = true;
        if (_closingInProgress) return;
        var vm = DataContext as MainViewModel;
        if (vm is not null && IsVisible && WindowWorkArea.Capture(this) is { } placement)
            vm.Ping.Store.Preferences.MainWindow = placement;

        if (!_exitRequested && _tray is not null && vm?.Appearance.HideToTrayOnClose == true)
        {
            _beforeHide = WindowState == WindowState.Minimized ? _lastVisibleState : WindowState;
            Hide();
            ShowInTaskbar = false;
            if (!vm.Ping.Store.Preferences.TrayHintShown)
            {
                _tray.ShowRestoreHint();
                vm.Ping.Store.Preferences.TrayHintShown = true;
            }
            return;
        }
        if (!_exitRequested && _tray is not null && !ConfirmActiveJobs()) return;
        _closingInProgress = true;
        IsEnabled = false;
        try { if (vm is not null) await vm.ShutdownAsync(); }
        catch (Exception ex) { MessageBox.Show(this, $"Shutdown/preferences: {ex.Message}", "NetStucked", MessageBoxButton.OK, MessageBoxImage.Warning); }
        finally { _tray?.Dispose(); _tray = null; _closedAfterCleanup = true; _ = Dispatcher.BeginInvoke(new Action(Close)); }
    }
}

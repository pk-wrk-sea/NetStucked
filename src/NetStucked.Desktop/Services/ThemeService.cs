using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using NetStucked.Infrastructure;

namespace NetStucked.Desktop.Services;

public sealed class ThemeService : IDisposable
{
    private readonly UserSettingsStore _store;
    public static string CurrentTheme { get; private set; } = "Light";
    public event Action? Changed;
    public ThemeService(UserSettingsStore store)
    {
        _store = store;
        Apply(store.Preferences.Theme);
        SystemEvents.UserPreferenceChanged += PreferenceChanged;
    }
    private void PreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {
            if (_store.Preferences.Theme == "System") Apply("System");
            else ApplyWindowsTextSize();
        }));
    }
    public void Apply(string preference)
    {
        if (preference is not ("Light" or "Dark" or "System")) preference = "Light";
        _store.Preferences.Theme = preference;
        bool dark = preference == "Dark";
        if (preference == "System")
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            dark = key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        CurrentTheme = dark ? "Dark" : "Light";
        if (Application.Current is not { } app) return;
        ApplyWindowsTextSize();
        foreach (var (name, light, night) in Palette)
        {
            var color = (Color)ColorConverter.ConvertFromString(dark ? night : light);
            if (app.Resources[name] is SolidColorBrush { IsFrozen: false } existing) existing.Color = color;
            else app.Resources[name] = new SolidColorBrush(color);
        }
        foreach (Window window in app.Windows) ApplyWindow(window);
        Changed?.Invoke();
    }
    public void RefreshMetrics() => ApplyWindowsTextSize();
    private void ApplyWindowsTextSize()
    {
        int percent = 100;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility");
            if (key?.GetValue("TextScaleFactor") is int value) percent = value;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException) { }
        ApplyTextScale(Math.Clamp(percent, 100, 225) / 100d);
        if (_store.Preferences.TableDensity == "Compact" && Application.Current is { } app)
        { app.Resources["TableRowHeight"] = Math.Ceiling(12 * Math.Clamp(percent, 100, 225) / 100d * 1.5) + 6; }
    }

    internal static void ApplyTextScale(double factor)
    {
        if (Application.Current is not { } app) return;
        foreach (int size in new[] { 9, 10, 11, 12, 13, 15, 16, 17, 18, 20, 22 })
            app.Resources["TextSize" + size] = size * factor;
        app.Resources["TableRowHeight"] = Math.Ceiling(12 * factor * 1.5) + 12;
        app.Resources["TableHeaderHeight"] = Math.Ceiling(11 * factor * 1.5) + 15;
    }

    public static void ApplyWindow(Window window)
    {
        window.SetResourceReference(Window.BackgroundProperty, "CanvasBrush");
        window.SetResourceReference(Window.ForegroundProperty, "TextBrush");
        window.Loaded -= ApplyDialogScale;
        window.Loaded += ApplyDialogScale;
        if (window.IsLoaded) ApplyDialogScale(window, new RoutedEventArgs());
        void SetChrome()
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != IntPtr.Zero)
            {
                int dark = CurrentTheme == "Dark" ? 1 : 0;
                _ = DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
            }
        }
        if (new WindowInteropHelper(window).Handle != IntPtr.Zero) SetChrome();
        else window.SourceInitialized += (_, _) => SetChrome();
    }
    private static void ApplyDialogScale(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window || window is MainWindow || window.Content is not FrameworkElement content) return;
        if (window.Owner?.DataContext is ViewModels.MainViewModel main)
            content.LayoutTransform = new ScaleTransform(main.Appearance.UiScale, main.Appearance.UiScale);
    }
    private static readonly (string Name, string Light, string Dark)[] Palette =
    [
        ("CanvasBrush", "#F5F8FC", "#101722"), ("SurfaceBrush", "#FFFFFF", "#182230"),
        ("SidebarBrush", "#FCFDFF", "#131C28"), ("InputBrush", "#FCFDFF", "#141E2B"),
        ("ControlBrush", "#F6F9FE", "#203048"), ("BorderBrush", "#DFE7F1", "#2E3D52"),
        ("BorderStrongBrush", "#C7D7EC", "#41546E"), ("AccentBrush", "#246BFD", "#75AAFF"),
        ("ActionBrush", "#246BFD", "#246BFD"), ("OnAccentBrush", "#FFFFFF", "#FFFFFF"),
        ("TextBrush", "#172B52", "#E4ECF7"), ("MutedBrush", "#567098", "#A0B1C8"),
        ("PlaceholderBrush", "#8A9CB5", "#7F94B0"), ("SelectionBrush", "#EDF5FF", "#20334E"),
        ("TableHeaderBrush", "#F5F8FD", "#141E2B"), ("AlternateRowBrush", "#FAFCFF", "#192637"),
        ("GridLineBrush", "#EAF0F7", "#27364B"), ("ScrollThumbBrush", "#CBD7E7", "#556981"),
        ("SuccessBrush", "#008454", "#56DBA4"), ("DangerBrush", "#C73542", "#FF8590"),
        ("WarningBrush", "#A76500", "#FFC16C"), ("DangerSurfaceBrush", "#FFF5F5", "#30212B"),
        ("DangerBorderBrush", "#FFB5B5", "#7F404B"), ("WarningSurfaceBrush", "#FFFAF1", "#332C22")
    ];
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    public void Dispose() => SystemEvents.UserPreferenceChanged -= PreferenceChanged;
}

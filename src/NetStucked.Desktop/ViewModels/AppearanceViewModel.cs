using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Desktop.Services;
using NetStucked.Infrastructure;

namespace NetStucked.Desktop.ViewModels;

public partial class AppearanceViewModel : ObservableObject
{
    private readonly ThemeService _theme;
    internal UserSettingsStore Store { get; }
    public bool HideToTrayOnClose
    {
        get => Store.Preferences.HideToTrayOnClose;
        set { Store.Preferences.HideToTrayOnClose = value; OnPropertyChanged(); }
    }
    public string[] WindowPresets { get; } = ["Auto · Fit work area", "1024 × 768", "1280 × 720", "1366 × 768", "1920 × 1080"];
    public string[] Densities { get; } = ["Comfortable", "Compact"];
    public int UiZoomPercent { get => Store.Preferences.UiZoomPercent; set { int next = Math.Clamp(value, 80, 150); if (next == UiZoomPercent) return; Store.Preferences.UiZoomPercent = next; OnPropertyChanged(); OnPropertyChanged(nameof(UiScale)); } }
    public double UiScale => UiZoomPercent / 100d;
    public string TableDensity { get => Store.Preferences.TableDensity; set { if (!Densities.Contains(value)) return; Store.Preferences.TableDensity = value; _theme.RefreshMetrics(); OnPropertyChanged(); } }
    public string WindowPreset { get => Store.Preferences.WindowPreset; set { if (!WindowPresets.Contains(value)) return; Store.Preferences.WindowPreset = value; OnPropertyChanged(); } }
    [RelayCommand] private void ZoomIn() => UiZoomPercent += 10;
    [RelayCommand] private void ZoomOut() => UiZoomPercent -= 10;
    [RelayCommand] private void ResetZoom() => UiZoomPercent = 100;
    public string[] Themes { get; } = ["Light", "Dark", "System"];
    [ObservableProperty] private string _selectedTheme;
    public bool IsDarkMode { get => ThemeService.CurrentTheme == "Dark"; set { SelectedTheme = value ? "Dark" : "Light"; OnPropertyChanged(); } }
    public bool FollowSystem { get => SelectedTheme == "System"; set { SelectedTheme = value ? "System" : ThemeService.CurrentTheme; OnPropertyChanged(); OnPropertyChanged(nameof(IsDarkMode)); } }
    public AppearanceViewModel(ThemeService theme, UserSettingsStore store) { Store = store; _theme = theme; _selectedTheme = store.Preferences.Theme; theme.Changed += () => OnPropertyChanged(nameof(IsDarkMode)); }
    partial void OnSelectedThemeChanged(string value) { _theme.Apply(value); OnPropertyChanged(nameof(IsDarkMode)); OnPropertyChanged(nameof(FollowSystem)); }
}

using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using NetStucked.Desktop.ViewModels;

namespace NetStucked.Desktop.Views;

public partial class WifiProfilesView : UserControl
{
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(int),
        typeof(WifiProfilesView), new PropertyMetadata(1));

    public WifiProfilesView()
    {
        InitializeComponent();
        Loaded += (_, _) => TrackViewModel(DataContext as WifiProfilesViewModel);
        Unloaded += (_, _) => TrackViewModel(null);
        DataContextChanged += (_, args) => { if (IsLoaded) TrackViewModel(args.NewValue as WifiProfilesViewModel); };
    }
    private WifiProfilesViewModel? _viewModel;

    public int Columns
    {
        get => (int)GetValue(ColumnsProperty);
        private set => SetValue(ColumnsProperty, value);
    }

    private void Profiles_SizeChanged(object sender, SizeChangedEventArgs args) =>
        Columns = Math.Clamp((int)(args.NewSize.Width / 219), 1, 4);

    private void TrackViewModel(WifiProfilesViewModel? viewModel)
    {
        if (_viewModel is not null) _viewModel.PropertyChanged -= OnViewModelChanged;
        _viewModel = viewModel;
        if (_viewModel is not null) _viewModel.PropertyChanged += OnViewModelChanged;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(WifiProfilesViewModel.Info))
            _ = Dispatcher.InvokeAsync(() =>
            {
                if (!IsVisible || _viewModel?.Info?.Preview == true) return;
                if (_viewModel?.Info is null) Profiles.BringIntoView(new Rect(0, 0, 1, 28));
                else InfoPanel.BringIntoView(new Rect(0, 0, 1, Math.Min(InfoPanel.ActualHeight, ((ScrollViewer)Content).ViewportHeight)));
            }, DispatcherPriority.Loaded);
        if (args.PropertyName == nameof(WifiProfilesViewModel.HasAttempt) && _viewModel?.HasAttempt == true)
            _ = Dispatcher.InvokeAsync(() => { if (IsVisible) Timeline.BringIntoView(); }, DispatcherPriority.Loaded);
    }

    private void BackToProfiles_Click(object sender, RoutedEventArgs e) => Profiles.BringIntoView(new Rect(0, 0, 1, 28));
}

using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Desktop;
using NetStucked.Desktop.Behaviors;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Infrastructure;
using Rectangle = System.Drawing.Rectangle;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    [StructLayout(LayoutKind.Sequential)] private struct CaptionRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct CaptionInfo
    {
        public int Size;
        public CaptionRect Bounds;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)] public uint[] States;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)] public CaptionRect[] Buttons;
    }
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern IntPtr ReadCaption(IntPtr hwnd, int msg, IntPtr wParam, ref CaptionInfo info);
    [DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern IntPtr HitCaption(IntPtr hwnd, int msg, IntPtr wParam, IntPtr point);
    private static void CheckMaximizeHit(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        var info = new CaptionInfo { Size = Marshal.SizeOf<CaptionInfo>(), States = new uint[6], Buttons = new CaptionRect[6] };
        ReadCaption(hwnd, 0x033F, IntPtr.Zero, ref info); // WM_GETTITLEBARINFOEX
        var box = info.Buttons[3]; // TITLEBARINFOEX maximize/restore button, in screen pixels.
        int y = (box.Top + box.Bottom) / 2;
        bool hitMaximize = false;
        for (int x = box.Left + 1; x < box.Right; x += 2)
        {
            var hit = HitCaption(hwnd, 0x84, IntPtr.Zero, new IntPtr((x & 0xffff) | (y << 16)));
            if (hit.ToInt32() == 9) { hitMaximize = true; break; }
        }
        Require(hitMaximize, "The native maximize button exposes a Windows HTMAXBUTTON hit region for Snap");
    }

    private static int RunWindowUx(string[] args)
    {
        string output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var errors = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        int exit = 0;
        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try { await CheckWindowUxAsync(app, output); Require(errors.Messages.Count == 0, "No WPF binding errors: " + string.Join(", ", errors.Messages.Take(3))); }
            catch (Exception ex) { exit = 1; Console.Error.WriteLine(ex); }
            finally { app.Shutdown(); }
        });
        app.Run();
        return exit;
    }

    private static async Task CheckWindowUxAsync(Application app, string output)
    {
        var area = new Rectangle(-1720, 48, 1720, 920);
        var saved = new SavedWindowPlacement("owned monitor", 100, 20, 800, 600, false);
        Require(WindowWorkArea.Fit(area, 1.25, saved, true) == new Rectangle(-1595, 73, 1000, 750), "Per-monitor placement uses a work-area-relative DIP offset, including negative origins");
        var small = new Rectangle(0, 0, 1366, 720);
        Require(small.Contains(WindowWorkArea.Fit(small, 1.5, saved with { Left = 1e20, Top = -1e20, Width = 5000 }, true)), "Oversized saved bounds fit a scaled laptop work area");
        var fallback = WindowWorkArea.Fit(small, 1.25, saved, false);
        Require(fallback.Left == (small.Width - fallback.Width) / 2, "A disconnected monitor falls back to a centered window");
        Require(small.Contains(WindowWorkArea.Fit(small, 1.5, saved with { Width = double.NaN }, true)), "Invalid geometry falls back independently of other preferences");
        string legacyDir = Path.Combine(output, "legacy-profile");
        Directory.CreateDirectory(legacyDir);
        await File.WriteAllTextAsync(Path.Combine(legacyDir, "settings.json"), """{"SchemaVersion":1,"TargetText":"retained"}""");
        var legacy = new UserSettingsStore(legacyDir);
        Require(legacy.Preferences.HideToTrayOnClose && legacy.Preferences.TargetText == "retained", "Legacy profiles keep close-to-tray and prior target text");

        var store = new UserSettingsStore(Path.Combine(output, "profile-" + Guid.NewGuid().ToString("N")));
        Require(!store.Preferences.HideToTrayOnClose, "New profiles default to exiting on Close");
        store.Preferences.MainWindow = saved with { Monitor = "disconnected", Width = 860, Height = 600 };
        await using var provider = App.ConfigureServices(store, new QaDialogs());
        var vm = provider.GetRequiredService<MainViewModel>();
        var window = provider.GetRequiredService<MainWindow>();
        app.MainWindow = window;
        window.DataContext = vm;
        window.ShowActivated = false;
        window.ShowInTaskbar = true;
        window.Opacity = 0;
        window.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var root = (FrameworkElement)window.Content;
        Require(WindowWorkArea.IsWithinWorkArea(window) && Math.Abs(window.Width - 860) <= 2, "Main window opens on an available monitor at the saved logical size");
        Require(window.WindowStyle == WindowStyle.SingleBorderWindow && window.ResizeMode == ResizeMode.CanResize, "Windows supplies the title bar and resize frame");
        Console.WriteLine(WindowWorkArea.Describe(window));
        CheckMaximizeHit(window);
        async Task Resize(double width, double height)
        {
            window.Width = width; window.Height = height;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
        }
        void CaptureClient(string name)
        {
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(output, name + ".png")); encoder.Save(file);
        }
        bool InClient(FrameworkElement element)
        {
            var bounds = element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));
            return element.IsVisible && bounds.Width > 0 && bounds.Height > 0 && bounds.Left >= -1 && bounds.Top >= -1 &&
                bounds.Right <= root.ActualWidth + 1 && bounds.Bottom <= root.ActualHeight + 1;
        }
        await Resize(1250, 740);
        var grid = Descendants<DataGrid>(root).Single(g => AutomationProperties.GetName(g) == "Realtime Results");
        var pingView = Descendants<AdaptivePaneGrid>(root).First(g => g.IsVisible);
        Require(!pingView.IsCompact && vm.ShowNavigationLabels, "Wide workspace displays two panes and the saved navigation labels");
        vm.Ping.TargetText = "127.0.0.1 Owned loopback";
        await vm.Ping.StartCommand.ExecuteAsync(null);
        await Until(() => { vm.Ping.Refresh(); return vm.Ping.Rows.Count == 1 && vm.Ping.Rows[0].Data.Received > 0; });
        vm.Ping.SelectedRow = vm.Ping.Rows[0];
        await Resize(500, 400);
        Require(pingView.IsCompact && !vm.ShowNavigationLabels && store.Preferences.SidebarExpanded, "Snap width uses compact panes and retains the wide navigation preference");
        vm.ToggleSidebarCommand.Execute(null);
        Require(vm.ShowNavigationLabels && vm.NavigationWidth == 64, "The narrow menu overlays the page");
        vm.NavigateCommand.Execute("Live Ping");
        var results = Descendants<RadioButton>(pingView).Single(b => Equals(b.Content, "Results"));
        results.IsChecked = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var stop = Descendants<Button>(pingView).Single(b => ReferenceEquals(b.Command, vm.Ping.StopCommand));
        CaptureClient("Ping-500-results");
        Require(InClient(stop) && stop.IsEnabled && grid.ActualHeight >= 60 && Descendants<DataGridCell>(grid).Any(cell => Equals(cell.Column?.Header, "Host") && InClient(cell)),
            "At 500 × 400 a live loopback result row and Stop are both visible");
        Descendants<RadioButton>(pingView).Single(b => Equals(b.Content, "History")).IsChecked = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Descendants<DataGrid>(pingView).Any(g => g.IsVisible && AutomationProperties.GetName(g) == "Selected target Ping History") &&
            vm.Ping.SelectedRow == vm.Ping.Rows[0] && vm.IsPingActive, "Switching to narrow History retains the running session and selected host");
        await vm.Ping.StopCommand.ExecuteAsync(null);
        await Resize(1250, 740);
        Require(ReferenceEquals(grid, Descendants<DataGrid>(root).Single(g => AutomationProperties.GetName(g) == "Realtime Results")) &&
            vm.ShowNavigationLabels, "Widening restores the layout around the original grid");
        foreach ((int width, int height) in new[] { (1093, 574), (1280, 672), (1920, 1000) })
        {
            await Resize(width, height);
            Require(pingView.IsVisible && grid.IsVisible && InClient(stop), $"Window content and controls reachable at {width} × {height} logical units");
        }
        foreach (string page in new[] { "Port Test", "Traceroute", "DNS Resolver", "MAC Checker" })
        {
            vm.NavigateCommand.Execute(page);
            await Resize(540, 480);
            var pane = Descendants<AdaptivePaneGrid>(root).Single(g => g.IsVisible);
            var choices = Descendants<RadioButton>(pane).Where(b => Equals(b.Content, pane.SecondLabel) && b.IsVisible).ToArray();
            Require(pane.IsCompact && choices.Length == 1 && InClient(choices[0]), page + " exposes a keyboard-accessible secondary pane when narrow");
            choices[0].IsChecked = true;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(Descendants<DataGrid>(pane).Any(g => g.IsVisible && g.ActualWidth > 0), page + " shows its secondary results or event log");
        }

        vm.NavigateCommand.Execute("Dashboard");
        await Resize(500,400);
        Require(vm.CurrentPage is OperationsDashboardViewModel, "Approved 1.0.0 Dashboard replaces Coming soon without initializing retired workflows");
        vm.NavigateCommand.Execute("Settings");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        ThemeService.ApplyTextScale(2);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var copy = Descendants<Button>(root).Single(b => Equals(b.Content, "Copy display info"));
        copy.BringIntoView();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(InClient(copy) && copy.FontSize >= 24, "At 200% text size the Settings action is readable and reachable");
        Exception? dialogFailure = null;
        _ = app.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            var dialog = app.Windows.Cast<Window>().Single(w => w.Title == "Probe Settings");
            try
            {
                dialog.MaxHeight = 250;
                dialog.UpdateLayout();
                var body = (FrameworkElement)dialog.Content;
                var save = Descendants<Button>(body).Single(b => Equals(b.Content, "Save"));
                var scroller = Descendants<ScrollViewer>(body).First();
                double before = save.TranslatePoint(new Point(), body).Y;
                scroller.ScrollToEnd();
                dialog.UpdateLayout();
                Require(scroller.ScrollableHeight > 0 && before >= 0 && before + save.ActualHeight <= body.ActualHeight + 1 &&
                    Math.Abs(save.TranslatePoint(new Point(), body).Y - before) < 1, "The Save action stays visible when a short dialog scrolls at 200% text");
            }
            catch (Exception ex) { dialogFailure = ex; }
            finally { dialog.DialogResult = false; }
        }));
        new WpfDialogService().EditPingSettings(new());
        if (dialogFailure is not null) throw dialogFailure;
        ThemeService.ApplyTextScale(1);

        window.WindowState = WindowState.Maximized;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(WindowWorkArea.IsWithinWorkArea(window), "The native maximized frame fits this monitor work area");
        window.EnableTray(true); vm.Appearance.HideToTrayOnClose = true;
        store.Preferences.TrayHintShown = true;
        window.Close();
        Require(!window.IsVisible, "Existing close-to-tray behavior hides the window");
        window.RestoreFromTray();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(window.IsVisible && window.WindowState == WindowState.Maximized, "Tray Restore retains the maximized state");
        window.WindowState = WindowState.Normal;
        await Resize(760, 540);
        vm.Appearance.HideToTrayOnClose = false;
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();
        window.Close();
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(12));
        var reloaded = new UserSettingsStore(store.DirectoryPath);
        Require(reloaded.Preferences.MainWindow is { Maximized: false, Width: > 755 and < 765 } && !reloaded.Preferences.HideToTrayOnClose,
            "Normal close drains jobs and persists the normal width and the selected close behavior");
    }
}

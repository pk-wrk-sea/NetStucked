using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.Behaviors;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Infrastructure;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private static int RunLayout102(string[] args)
    {
        string output = Path.GetFullPath(args[1]); Directory.CreateDirectory(output);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var errors = new BindingErrors(); PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        int exit = 0;
        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                var store = new UserSettingsStore(Path.Combine(output, "isolated-profile"));
                store.Preferences.Columns["Trace"] = [new("Address", 0, 125, true, false), new("Last", 1, 90, true, false)];
                await using var provider = App.ConfigureServices(store, new QaDialogs());
                var vm = provider.GetRequiredService<MainViewModel>();
                var window = provider.GetRequiredService<MainWindow>(); window.DataContext = vm; app.MainWindow = window; window.Show();
                vm.Subnet.Input = "192.0.2.10/24";
                // Owned presentation fixtures only. No DNS/MAC/provider/update or network command is invoked.
                vm.Dns.Results.Add(new(DateTimeOffset.UtcNow, "fixture.example", "A", "192.0.2.53", "Success", 1, "QA fixture",
                    [new("fixture.example", "A", 60, "192.0.2.10", "Answer")], ""));
                var profiles = new[] { ("wide",1600,900,100,1d), ("normal",1280,800,100,1d), ("laptop",900,600,100,1d),
                    ("narrow",500,400,100,1d), ("normal150",1280,800,150,1d), ("laptop150",900,600,150,1d),
                    ("narrow150",500,400,150,1d), ("text200",900,600,100,2d), ("narrowText200",500,400,100,2d) };
                foreach (string appearance in new[] { "Light", "Dark" }) foreach (var (name,width,height,zoom,textScale) in profiles)
                {
                    provider.GetRequiredService<ThemeService>().Apply(appearance);
                    vm.Appearance.UiZoomPercent = zoom; ThemeService.ApplyTextScale(textScale);
                    window.Width = width; window.Height = height;
                    foreach (string page in new[] { "Dashboard", "Traceroute", "DNS Resolver", "Subnet Calculator", "Port Test", "Settings", "Updates" })
                    {
                        vm.NavigateCommand.Execute(page); await LayoutIdle(window);
                        var pane = Descendants<AdaptivePaneGrid>(window).FirstOrDefault(p => p.IsVisible);
                        if (pane?.IsCompact == true)
                        {
                            var choices = Descendants<RadioButton>(pane).Where(b => b.Content is string).ToArray();
                            Require(choices.All(b => b.TranslatePoint(new Point(), pane).X + b.ActualWidth <= pane.ActualWidth + 1), $"{appearance}/{name}/{page}: all pane labels fit");
                            choices.Single(b => Equals(b.Content, page == "DNS Resolver" ? pane.SecondLabel : pane.FirstLabel)).IsChecked = true;
                            await LayoutIdle(window);
                        }
                        if (page == "Traceroute")
                        {
                            vm.Trace.Rows.Clear();
                            vm.Trace.Rows.Add(new(new(1, "192.0.2.1", "fixture.example", "Owned presentation fixture", "Success", 1, 1, 1, 1, 0, 1, 1, 0, 0, DateTimeOffset.UtcNow), (_, _) => { }));
                            vm.Trace.Results.Refresh(); await LayoutIdle(window);
                        }
                        if (page is "Dashboard" or "Traceroute" or "DNS Resolver" or "Subnet Calculator")
                        {
                            foreach (var grid in Descendants<DataGrid>(window).Where(g => g.IsVisible))
                            {
                                Require(grid.ActualHeight >= 100 && double.IsFinite(grid.ActualHeight) && grid.EnableRowVirtualization,
                                    $"{appearance}/{name}/{page}: {AutomationProperties.GetName(grid)} has finite usable height and virtualization");
                                if (grid.Items.Count == 0) continue;
                                grid.ScrollIntoView(grid.Items[0]); await LayoutIdle(window);
                                var row = (DataGridRow?)grid.ItemContainerGenerator.ContainerFromIndex(0);
                                Require(row is not null, $"{appearance}/{name}/{page}: fixture or actual row is generated");
                                row!.BringIntoView(new Rect(0, 0, 1, row.ActualHeight)); await LayoutIdle(window);
                                // Exercise the containing page scrollbar as a user can. DataGrid consumes
                                // its own BringIntoView event; that does not scroll the containing form.
                                await LayoutReveal(row, window);
                                Require(LayoutRowReachable(row, window), $"{appearance}/{name}/{page}: complete first row is vertically reachable");
                            }
                        }
                        if (page == "Port Test")
                        {
                            var hosts = Descendants<TextBox>(window).Single(b => AutomationProperties.GetName(b) == "Port test hosts or CIDR");
                            await LayoutReveal(hosts, window);
                            Require(LayoutRowReachable(hosts, window), $"{appearance}/{name}: Port host editor is fully reachable after pane-label wrapping");
                            var ports = Descendants<TextBox>(window).Single(b => AutomationProperties.GetName(b) == "Ports to test");
                            await LayoutReveal(ports, window);
                            Require(LayoutRowReachable(ports, window), $"{appearance}/{name}: TCP ports editor is reachable");
                            var stop = Descendants<Button>(window).Single(b => Equals(b.Content, "● Stop"));
                            await LayoutReveal(stop, window);
                            Require(LayoutRowReachable(stop, window), $"{appearance}/{name}: Port Stop remains reachable");
                            var warning = Descendants<TextBlock>(window).Single(b => AutomationProperties.GetName(b) == "Port scan security warning");
                            await LayoutReveal(warning, window);
                            Require(LayoutRowReachable(warning, window) && warning.Text.StartsWith("* Warning: Port scanning"), $"{appearance}/{name}: complete red security warning is reachable");
                        }
                        if (page == "Settings")
                        {
                            var plus = Descendants<Button>(window).Single(b => AutomationProperties.GetName(b) == "Zoom in application");
                            plus.BringIntoView(); await LayoutIdle(window);
                            Require(LayoutRowReachable(plus, window), $"{appearance}/{name}: Zoom plus is reachable");
                        }
                        if (page == "Updates")
                        {
                            var check = Descendants<CheckBox>(window).Single(b => AutomationProperties.GetName(b) == "Acknowledge unsigned project installers");
                            Require(check.Content is TextBlock { TextWrapping: TextWrapping.Wrap } text && text.Text == "Allow hash-verified unsigned installers from this project",
                                $"{appearance}/{name}: complete unsigned acknowledgement wraps without changing meaning");
                            var actions = Descendants<AdaptiveButtonGrid>(window).Single();
                            foreach (Button button in actions.Children)
                            {
                                button.BringIntoView(); await LayoutIdle(window);
                                Require(LayoutRowReachable(button, window) && button.Content is TextBlock { TextWrapping: TextWrapping.Wrap },
                                    $"{appearance}/{name}: complete update action is reachable");
                            }
                        }
                        var root = (FrameworkElement)window.Content;
                        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32); bitmap.Render(root);
                        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var file = File.Create(Path.Combine(output, $"{appearance}-{name}-{page.Replace(' ', '-')}.png")); encoder.Save(file);
                    }
                }
                ThemeService.ApplyTextScale(1); vm.Appearance.UiZoomPercent = 100;
                vm.NavigateCommand.Execute("Traceroute"); await LayoutIdle(window);
                var traceGrid = Descendants<DataGrid>(window).Single(g => g.IsVisible && AutomationProperties.GetName(g) == "Traceroute Results");
                Require(traceGrid.Columns.Single(c => Equals(c.Header, "Address")).DisplayIndex == 0 && traceGrid.Columns.Single(c => Equals(c.Header, "Last (ms)")).DisplayIndex == 1,
                    "Existing stable-key column order survives default column reprioritization and layout transitions");
                vm.NavigateCommand.Execute("DNS Resolver"); window.Width = 1280; window.Height = 800; await LayoutIdle(window);
                var dnsPane = Descendants<AdaptivePaneGrid>(window).Single(p => p.IsVisible);
                if (dnsPane.IsCompact) { Descendants<RadioButton>(dnsPane).Single(b => Equals(b.Content, "Results")).IsChecked = true; await LayoutIdle(window); }
                var selectedDns = vm.Dns.Results[0]; vm.Dns.SelectedRow = selectedDns;
                for (int i = 1; i < 4096; i++) vm.Dns.Results.Add(selectedDns with { Name = $"fixture-{i}.example" });
                await LayoutIdle(window);
                var dnsGrid = Descendants<DataGrid>(window).Single(g => g.IsVisible && AutomationProperties.GetName(g) == "DNS resolver results");
                Require(Descendants<DataGridRow>(dnsGrid).Count() < 300 && vm.Dns.Results.Count == 4096 && vm.Dns.SelectedRow == selectedDns,
                    "4,096 fixture rows retain selection with bounded realized rows in the scrollable layout");
                vm.NavigateCommand.Execute("Settings"); await LayoutIdle(window);
                vm.Appearance.ZoomInCommand.Execute(null); Require(vm.Appearance.UiZoomPercent == 110, "Zoom plus changes zoom by one step");
                vm.Appearance.ZoomOutCommand.Execute(null); Require(vm.Appearance.UiZoomPercent == 100, "Zoom minus changes zoom by one step");
                Require(vm.TraceWorkspace.Sessions.Count == 1 && !vm.IsPingActive && !vm.IsTraceActive && !vm.IsPortActive && !vm.Dns.IsRunning && !vm.Mac.IsRunning, "Layout transitions never start probes or create sessions");
                await vm.ShutdownAsync(); window.DataContext = null; window.Close();
                Require(errors.Messages.Count == 0, "No layout binding errors: " + string.Join("; ", errors.Messages.Take(3)));
                Console.WriteLine("LAYOUT 1.0.2 QA PASSED: owned presentation fixtures, not physical DPI/human acceptance");
            }
            catch (Exception ex) { exit = 1; Console.Error.WriteLine(ex); }
            finally { app.Shutdown(); }
        });
        app.Run(); return exit;
    }

    private static async Task LayoutIdle(Window window) { await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); window.UpdateLayout(); }
    private static async Task LayoutReveal(FrameworkElement element, Window window)
    {
        for (DependencyObject? parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is ScrollViewer scroller && !scroller.CanContentScroll)
            {
                double top = element.TranslatePoint(new Point(), scroller).Y;
                double bottom = element.TranslatePoint(new Point(0, element.ActualHeight), scroller).Y;
                if (bottom > scroller.ViewportHeight + 1) Console.WriteLine($"Reveal {AutomationProperties.GetName(element)} top={top} bottom={bottom} viewport={scroller.ViewportHeight} extent={scroller.ExtentHeight} offset={scroller.VerticalOffset}");
                if (bottom > scroller.ViewportHeight) scroller.ScrollToVerticalOffset(scroller.VerticalOffset + bottom - scroller.ViewportHeight);
                else if (top < 0) scroller.ScrollToVerticalOffset(scroller.VerticalOffset + top);
                await LayoutIdle(window);
            }
    }
    private static bool LayoutRowReachable(FrameworkElement element, Window window)
    {
        var root = (FrameworkElement)window.Content;
        var bounds = element.TransformToAncestor(root).TransformBounds(new Rect(element.RenderSize));
        if (bounds.Top < -1 || bounds.Bottom > root.ActualHeight + 1 || bounds.Height <= 0) { Console.WriteLine($"Unreachable root {bounds}, client {root.ActualHeight}"); return false; }
        for (DependencyObject? parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is ScrollContentPresenter presenter)
            {
                var local = element.TransformToAncestor(presenter).TransformBounds(new Rect(element.RenderSize));
                if (local.Top < -1 || local.Bottom > presenter.ActualHeight + 1) { Console.WriteLine($"Unreachable presenter {local}, viewport {presenter.ActualHeight}"); return false; }
            }
        return true;
    }
}

using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Infrastructure;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private static int RunSidebarPerformance(string[] args)
    {
        string output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        bool baseline = args.Contains("--baseline");
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var errors = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        int exit = 0;
        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                var store = new UserSettingsStore(Path.Combine(output, "profile-" + Guid.NewGuid().ToString("N")));
                var probe = new Scale100Probe();
                var dialogs = new QaDialogs { ConfirmGeneral = true };
                await using var provider = App.ConfigureServices(store, dialogs, services =>
                {
                    services.AddSingleton<IIcmpProbe>(probe);
                    services.AddSingleton<ITcpProbe>(new OwnedScaleTcp());
                    services.AddSingleton<IReleaseSource>(new ReleaseFixture());
                    services.AddSingleton<IDnsResolver, OwnedScaleDns>();
                    services.AddSingleton<IDnsTestClient, OwnedScaleDnsTests>();
                    services.AddSingleton<IMacVendorLookup, QaMacLookup>();
                });
                var vm = provider.GetRequiredService<MainViewModel>();
                var window = provider.GetRequiredService<MainWindow>();
                window.DataContext = vm; app.MainWindow = window; window.Show();
                vm.NavigateCommand.Execute("Multi-Point Capture");
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(vm.CurrentPage == vm.Capture && Descendants<Button>(window).Any(button =>
                    button.IsVisible && button.Command == vm.Capture.OpenCommand), "Capture menu offers an explicit offline analyzer action");
                Require(File.Exists(Path.Combine(AppContext.BaseDirectory, "Capture", "index.html")), "Analyzer is packaged beside the desktop app");
                vm.NavigateCommand.Execute("Port Test");
                window.Width = 1280; window.Height = 800;
                vm.Port.PortNumbers = "22,80,443,8443";
                string hosts = string.Join('\n', Enumerable.Range(0, 4096).Select(i => $"10.201.{i / 256}.{i % 256} owned-{i}"));
                vm.Port.TargetText = hosts;
                await Task.Delay(250);
                var inputTimes = new List<double>();
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 12; i++)
                {
                    long start = Stopwatch.GetTimestamp();
                    vm.Port.TargetText = hosts + " edit-" + i;
                    inputTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                }
                long burstBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
                if (!baseline)
                {
                    Require(!vm.Port.StartCommand.CanExecute(null), "Port Start invalidates immediately while edited scope awaits validation");
                    vm.Port.ScopeAcknowledged = true;
                    Require(!vm.Port.ScopeAcknowledged, "Scope cannot be acknowledged before the latest input is validated");
                }
                // The Background-priority validation tick may wait behind large TextBox layout
                // on a slower runner. Observe completion instead of assuming a wall-clock delay.
                await Until(() => { vm.Port.ScopeAcknowledged = true; return vm.Port.StartCommand.CanExecute(null); });
                vm.Port.ScopeAcknowledged = false;
                Require(vm.Port.RequiresScopeAcknowledgement, "Latest 4096-host/four-port input still requires explicit scope acknowledgement");
                vm.Port.ScopeAcknowledged = true;
                Require(vm.Port.StartCommand.CanExecute(null), "Latest bounded port scope becomes startable after validation and acknowledgement");
                vm.Port.PortNumbers = "0";
                Require(!vm.Port.StartCommand.CanExecute(null), "Invalid port edit cannot use previously valid Start state");
                await Task.Delay(250);
                Require(!vm.Port.StartCommand.CanExecute(null) && !vm.Port.ScopeAcknowledged, "Invalid input remains blocked and resets scope acknowledgement");
                Require(probe.Calls == 0, "Editing and validation never start probes");
                vm.Port.TargetText = "127.0.0.1 owned fixture"; vm.Port.PortNumbers = "443";
                await Task.Delay(250);

                var toggleTimes = new List<double>();
                if (!baseline)
                {
                    vm.NavigateCommand.Execute("Live Ping");
                    vm.Ping.TargetText = "127.0.0.1 owned UI fixture";
                    await vm.Ping.StartCommand.ExecuteAsync(null);
                    await Until(() => { vm.Ping.Refresh(); return vm.Ping.Rows.Any(r => r.Data.Received > 0); });
                    vm.Ping.SelectedRow = vm.Ping.Rows[0];
                    var selected = vm.Ping.SelectedRow;
                    var grid = Descendants<DataGrid>(window).Single(g => AutomationProperties.GetName(g) == "Realtime Results");
                    var button = (Button)window.FindName("SidebarEdgeToggle");
                    foreach (string appearance in new[] { "Light", "Dark" })
                    {
                        provider.GetRequiredService<ThemeService>().Apply(appearance);
                        foreach (int zoom in new[] { 100, 150 })
                        {
                            vm.Appearance.UiZoomPercent = zoom;
                            foreach (int width in new[] { 1280, 500 })
                            {
                                window.Width = width; window.Height = 600;
                                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                                bool labels = vm.ShowNavigationLabels;
                                double panel = vm.NavigationPanelWidth;
                                for (int click = 0; click < 2; click++)
                                {
                                    Require(button.IsVisible && button.ActualWidth >= 28 && button.ActualHeight >= 40, "Edge toggle remains visible at " + appearance + " " + width + " / " + zoom + "%");
                                    var center = button.TranslatePoint(new Point(button.ActualWidth / 2, button.ActualHeight / 2), window);
                                    DependencyObject? hit = window.InputHitTest(center) as DependencyObject;
                                    while (hit is not null && hit != button) hit = VisualTreeHelper.GetParent(hit);
                                    Require(hit == button && button.Focus(), "Edge toggle accepts pointer hit and keyboard focus");
                                    long start = Stopwatch.GetTimestamp();
                                    ((IInvokeProvider)new ButtonAutomationPeer(button).GetPattern(PatternInterface.Invoke)).Invoke();
                                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                                    toggleTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                                    Require(vm.ShowNavigationLabels != labels, "Edge toggle changes navigation labels through its real command");
                                    labels = vm.ShowNavigationLabels;
                                }
                                Require(vm.NavigationPanelWidth == panel && ReferenceEquals(selected, vm.Ping.SelectedRow) && vm.IsPingActive &&
                                    ReferenceEquals(grid, Descendants<DataGrid>(window).Single(g => AutomationProperties.GetName(g) == "Realtime Results")),
                                    "Collapse/expand preserves the running probe, selection and existing grid");
                            }
                        }
                    }
                    vm.Appearance.UiZoomPercent = 100;
                    window.Width = 1280; window.Height = 800;
                    window.Hide();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    long hiddenSent = vm.Ping.Sent;
                    await Until(() => vm.Ping.DiagnosticsSnapshot().Sum(r => r.Sent) > hiddenSent);
                    Require(vm.Ping.Sent == hiddenSent && vm.IsPingActive, "Hidden window suspends table presentation while its probe engine continues");
                    window.Show();
                    await Until(() => vm.Ping.Sent > hiddenSent);
                    Require(ReferenceEquals(selected, vm.Ping.SelectedRow), "Restoring a hidden window catches up without losing selection");
                    window.WindowState = WindowState.Minimized;
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    long minimizedSent = vm.Ping.Sent;
                    await Until(() => vm.Ping.DiagnosticsSnapshot().Sum(r => r.Sent) > minimizedSent);
                    Require(vm.Ping.Sent == minimizedSent, "Minimized window also suspends table presentation without stopping probes");
                    window.WindowState = WindowState.Normal;
                    await Until(() => vm.Ping.Sent > minimizedSent);
                    Require(vm.IsPingActive && ReferenceEquals(selected, vm.Ping.SelectedRow), "Restoring from minimized resumes presentation and preserves the session");
                    vm.NavigateCommand.Execute("Traceroute");
                    await Capture100(window, output, "Sidebar-Dark-expanded", 1280, 800);
                    vm.ToggleSidebarCommand.Execute(null);
                    await Capture100(window, output, "Sidebar-Dark-collapsed", 1280, 800);
                    await vm.Ping.StopCommand.ExecuteAsync(null);
                    if (args.Length > 2 && int.TryParse(args[2], out int seconds))
                        await CheckMixedPerformanceAsync(window, vm, probe, dialogs, output, seconds);
                }
                await File.WriteAllTextAsync(Path.Combine(output, "interaction-performance.json"), JsonSerializer.Serialize(new
                {
                    Baseline = baseline, Hosts = 4096, PortsPerHost = 4, RapidEdits = inputTimes.Count,
                    InputSetterTotalMs = inputTimes.Sum(), InputSetterMaxMs = inputTimes.Max(), InputBurstAllocatedBytes = burstBytes,
                    ToggleLayoutMaxMs = toggleTimes.DefaultIfEmpty().Max(), ToggleLayoutMeanMs = toggleTimes.DefaultIfEmpty().Average(),
                    FixtureOnly = true, WorkingNetworkTested = false
                }, new JsonSerializerOptions { WriteIndented = true }));
                await vm.ShutdownAsync(); window.DataContext = null; window.Close();
                Require(errors.Messages.Count == 0, "No sidebar/performance WPF binding errors: " + string.Join(";", errors.Messages.Take(3)));
            }
            catch (Exception ex) { exit = 1; Console.Error.WriteLine(ex); }
            finally { app.Shutdown(); }
        });
        app.Run(); return exit;
    }

    private static async Task CheckMixedPerformanceAsync(MainWindow window, MainViewModel vm, Scale100Probe probe, QaDialogs dialogs, string output, int seconds)
    {
        Require(seconds is >= 60 and <= 900, "Mixed fixture soak is bounded to 60–900 seconds");
        string hosts = string.Join('\n', Enumerable.Range(0, 4096).Select(i => $"10.202.{i / 256}.{i % 256} owned-{i}"));
        vm.NavigateCommand.Execute("Live Ping");
        vm.Ping.TargetText = hosts;
        await vm.Ping.StartCommand.ExecuteAsync(null);
        vm.Port.TargetText = hosts; vm.Port.PortNumbers = "22,80,443,8443";
        await Until(() => { vm.Port.ScopeAcknowledged = true; return vm.Port.StartCommand.CanExecute(null); });
        await vm.Port.StartCommand.ExecuteAsync(null);
        while (vm.TraceWorkspace.Sessions.Count < 5) { vm.Trace.Target = "127.0.0.1"; vm.TraceWorkspace.AddSessionCommand.Execute(null); }
        int traceNumber = 2;
        foreach (var trace in vm.TraceWorkspace.Sessions) { trace.Target = $"127.0.0.{traceNumber++}"; await trace.StartCommand.ExecuteAsync(null); }
        vm.Ping.Refresh(); vm.Port.Refresh();
        Require(vm.Ping.Rows.Count == 4096 && vm.Port.Rows.Count == 16384, "Mixed fixture admits 4096 Ping rows and 16384 TCP endpoints alongside five traces");
        var gaps = new List<double>();
        long last = Stopwatch.GetTimestamp();
        var beat = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Input, (_, _) =>
        {
            long now = Stopwatch.GetTimestamp(); gaps.Add(Stopwatch.GetElapsedTime(last, now).TotalMilliseconds); last = now;
        }, Dispatcher.CurrentDispatcher);
        var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        long memoryStart = process.PrivateMemorySize64;
        var samples = new List<object>();
        var dashboardTimes = new List<double>();
        var clock = Stopwatch.StartNew(); beat.Start();
        try
        {
            vm.Dns.UseSystemResolvers = false; vm.Dns.ResolverText = "127.0.0.1";
            vm.Dns.TargetText = string.Join('\n', Enumerable.Range(0, 4096).Select(i => $"owned{i}.example"));
            vm.Mac.TargetText = string.Join('\n', Enumerable.Range(0, 4096).Select(i => $"00:11:22:{i >> 16:X2}:{i >> 8 & 255:X2}:{i & 255:X2}"));
            await Task.WhenAll(vm.Dns.StartCommand.ExecuteAsync(null), vm.Mac.StartCommand.ExecuteAsync(null));
            Require(vm.Dns.Results.Count == 4096 && vm.Mac.Results.Count == 4096, "Concurrent DNS/MAC batches finish through owned adapters while monitoring runs");
            int phase = -1;
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                int next = (int)(clock.Elapsed.TotalSeconds / 15);
                if (next != phase)
                {
                    phase = next;
                    string page = new[] { "Live Ping", "Port Test", "Dashboard", "Traceroute" }[phase % 4];
                    vm.NavigateCommand.Execute(page);
                    vm.ToggleSidebarCommand.Execute(null);
                    process.Refresh();
                    samples.Add(new { Seconds = clock.Elapsed.TotalSeconds, Page = page, PrivateBytes = process.PrivateMemorySize64 });
                    Console.WriteLine($"Mixed fixture {clock.Elapsed.TotalSeconds:0}s: {page}, private={process.PrivateMemorySize64}");
                }
                if (vm.SelectedPage == "Dashboard")
                {
                    long start = Stopwatch.GetTimestamp(); vm.Operations.Refresh(true);
                    dashboardTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                }
                await Task.Delay(500);
            }
        }
        finally { beat.Stop(); }
        double elapsed = clock.Elapsed.TotalSeconds;
        process.Refresh();
        double cpuCorePercent = (process.TotalProcessorTime - cpuStart).TotalSeconds / elapsed * 100;
        long memoryEnd = process.PrivateMemorySize64;
        Require(vm.Ping.DiagnosticsSnapshot().All(r => r.Sent > 0), "Mixed load gives every Ping target an attempt");
        if (seconds >= 150) Require(vm.Port.DiagnosticsSnapshot().All(r => r.Attempts > 0), "Mixed load gives every TCP endpoint an attempt");
        long stopStart = Stopwatch.GetTimestamp();
        await vm.PrepareForUpdateAsync();
        double stopMs = Stopwatch.GetElapsedTime(stopStart).TotalMilliseconds;
        Require(probe.Active == 0 && probe.Overlap == 0 && !vm.IsPingActive && !vm.IsTraceActive && !vm.IsPortActive, "Mixed Stop drains all monitoring without overlapping ICMP work");
        long exportStart = Stopwatch.GetTimestamp();
        await vm.Port.ExportCommand.ExecuteAsync(null);
        double exportMs = Stopwatch.GetElapsedTime(exportStart).TotalMilliseconds;
        int exportChars = dialogs.Exports.Last().Length;
        dialogs.Exports.Clear();
        var sorted = gaps.Order().ToArray();
        double p95 = sorted[(int)((sorted.Length - 1) * .95)];
        await File.WriteAllTextAsync(Path.Combine(output, "mixed-performance.json"), JsonSerializer.Serialize(new
        {
            PingTargets = 4096, PortEndpoints = 16384, TraceSessions = 5, DnsRows = 4096, MacRows = 4096,
            Seconds = elapsed, HeartbeatP95Ms = p95, HeartbeatMaxMs = sorted.Max(),
            CpuCorePercent = cpuCorePercent, CpuMachinePercent = cpuCorePercent / Environment.ProcessorCount,
            PrivateBytesStart = memoryStart, PrivateBytesEnd = memoryEnd, StopMs = stopMs,
            DashboardMaxMs = dashboardTimes.DefaultIfEmpty().Max(), ExportIncludingFlushMs = exportMs, ExportCharacters = exportChars,
            Samples = samples, FixtureOnly = true, WorkingNetworkTested = false
        }, new JsonSerializerOptions { WriteIndented = true }));
        Require(p95 < 100, "Mixed fixture input heartbeat p95 stays below the proposed 100 ms target");
    }
}

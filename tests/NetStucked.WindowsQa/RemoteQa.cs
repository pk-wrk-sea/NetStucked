using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.ViewModels;
using NetStucked.Infrastructure;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private sealed class RemoteFixtureVault : ISecretVault
    {
        public string Read(string reference) => "fixture-only";
        public void Write(string reference, string secret) => throw new NotSupportedException();
        public void Delete(string reference) => throw new NotSupportedException();
    }
    private static int RunRemoteQa(string[] args)
    {
        var output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        using var server = Process.Start(new ProcessStartInfo("python")
        {
            ArgumentList = { Path.GetFullPath("tests/fixtures/remote_diag_server.py") },
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        })!;
        try
        {
            int port = int.Parse(server.StandardOutput.ReadLine()!);
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
            var errors = new BindingErrors();
            PresentationTraceSources.DataBindingSource.Listeners.Add(errors);
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
            int rc = 0;
            _ = app.Dispatcher.InvokeAsync(async () =>
            {
                RemoteDiagnosticsViewModel? vm = null;
                try
                {
                    var store = new UserSettingsStore(Path.Combine(output, Guid.NewGuid().ToString("N")));
                    var dialogs = new QaDialogs { ConfirmGeneral = true };
                    await using var provider = App.ConfigureServices(store, dialogs, services =>
                    {
                        services.AddSingleton<ISecretVault, RemoteFixtureVault>();
                        services.AddSingleton<IReleaseSource>(new ReleaseFixture());
                        services.AddSingleton<IDnsResolver, OwnedScaleDns>();
                        services.AddSingleton<IIcmpProbe>(new Scale100Probe());
                    });
                    var profiles = provider.GetRequiredService<RemoteProfileStore>();
                    var profile = new RemoteProfile(Guid.NewGuid(), "BRANCH-LAB", "127.0.0.1", port, CiscoPlatform.IOSXE, "fixture");
                    profiles.Write([profile]);
                    var main = provider.GetRequiredService<MainViewModel>();
                    var window = provider.GetRequiredService<MainWindow>();
                    window.DataContext = main; app.MainWindow = window; window.Show(); window.Width = 1280; window.Height = 800;
                    main.NavigateCommand.Execute("Remote Diagnostics");
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    vm = (RemoteDiagnosticsViewModel)main.CurrentPage;
                    async Task Snap(string name)
                    {
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        window.UpdateLayout();
                        var image = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        image.Render(window);
                        var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(image));
                        using var file = File.Create(Path.Combine(output, name + ".png")); png.Save(file);
                    }
                    var device = vm.Selected!;
                    Require(!vm.HasJobs, "No automatic connection");
                    vm.StartCommand.Execute("Test");
                    await Until(() => !vm.HasJobs);
                    Console.WriteLine(vm.Message);
                    Require(profiles.Read()[0].Fingerprint.Length > 20 && vm.Message.Contains("passed"), "SSH test prompts, pins and disconnects");
                    try
                    {
                        await using var unexpected = await provider.GetRequiredService<IRemoteTransport>().ConnectAsync(profile with { Fingerprint = "wrong" }, default);
                        throw new Exception("Unexpected trust");
                    }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("changed")) { Require(true, "Changed key blocked"); }
                    vm.StartCommand.Execute("Idle"); await Until(() => device.Open == 1);
                    string idle = vm.Sessions[0].Id;
                    device.Targets = device.Destination = "203.0.113.8"; device.TraceInterval = 1;
                    vm.StartCommand.Execute("Ping"); vm.StartCommand.Execute("Trace");
                    await Until(() => device.Hops.Count == 3 && device.Pings[0].Received > 0);
                    Require(vm.Sessions.Count == 2 && idle == vm.Sessions[0].Id, "Separate Ping and Trace, first reuses idle session");
                    await Snap("manager");
                    vm.Tab = 1; await Snap("ping");
                    vm.PauseCommand.Execute("Ping");
                    int sent = device.Pings[0].Sent;
                    main.NavigateCommand.Execute("Live Ping");
                    await Until(() => device.Hops[1].RouteChanges >= 2);
                    Require(vm.Sessions.Count == 2 && device.Pings[0].Sent == sent, "Pause retains SSH, other trace continues while hidden");
                    main.NavigateCommand.Execute("Remote Diagnostics"); vm.Tab = 2;
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    var button = Descendants<Button>(window).First(b => b.Command == vm.ShowHistoryCommand && b.CommandParameter is RemoteHop { Hop: 2 });
                    button.Command.Execute(button.CommandParameter);
                    Require(device.SelectedHop?.History.Length >= 2 && device.SelectedHop.History.Any(c => c.Skipped == 1), "Hop drill-down skips timeout, retains return");
                    await Snap("trace");
                    window.Width = 935; window.Height = 655; await Snap("narrow");
                    await vm.StopCommand.ExecuteAsync("Trace");
                    Require(vm.Sessions.Count == 1, "Stop closes only selected task");
                    vm.StartCommand.Execute("Ping"); await Until(() => device.Pings[0].Sent > sent);
                    await vm.DisconnectCommand.ExecuteAsync("All"); Require(!vm.HasJobs, "Disconnect all drained");
                    vm.StartCommand.Execute("Trace"); await Until(() => device.Hops.Count == 3);
                    await main.PrepareForUpdateAsync(); Require(!vm.HasJobs, "Updater closes remote jobs");
                    await main.ShutdownAsync(); window.DataContext = null; window.Close();
                    Require(errors.Messages.Count == 0, "WPF bindings " + string.Join(";", errors.Messages.Take(4)));
                }
                catch (Exception ex) { rc = 1; Console.Error.WriteLine(vm?.Message); Console.Error.WriteLine(ex); }
                finally { app.Shutdown(); }
            });
            app.Run(); return rc;
        }
        finally { if (!server.HasExited) { server.Kill(); server.WaitForExit(); } }
    }
}

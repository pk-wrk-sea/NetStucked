using System.Diagnostics;
using System.IO;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Desktop.Views;
using NetStucked.Infrastructure;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private static int RunWifiProfilesQa(string[] args)
    {
        string output = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(output);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var listener = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        int exit = 0;
        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                await CheckWifiProfilesAsync(app, output);
                Require(listener.Messages.Count == 0, "Wi-Fi WPF bindings: " + string.Join("; ", listener.Messages.Take(4)));
            }
            catch (Exception exception) { exit = 1; Console.Error.WriteLine(exception); }
            finally { app.Shutdown(); }
        });
        app.Run();
        return exit;
    }

    private static async Task CheckWifiProfilesAsync(Application app, string output)
    {
        var fixture = new WifiProfileFixture();
        var dialogs = new WifiDialogFixture();
        var vault = new WindowsWifiCredentialVault();
        await using var provider = App.ConfigureServices(new UserSettingsStore(Path.Combine(output, "isolated")), new QaDialogs(), services =>
        {
            services.AddSingleton<IWifiService>(fixture);
            services.AddSingleton<IWifiConnectionDiagnostics>(fixture);
            services.AddSingleton<IWifiCredentialVault>(vault);
            services.AddSingleton<IWifiAccountDialogs>(dialogs);
        });
        var main = provider.GetRequiredService<MainViewModel>();
        var window = provider.GetRequiredService<MainWindow>();
        window.DataContext = main;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        app.MainWindow = window;
        window.Show();
        try
        {
            Require(!provider.GetRequiredService<Lazy<WifiProfilesViewModel>>().IsValueCreated, "Wi-Fi reads stay lazy at startup");
            main.NavigateCommand.Execute("Wi-Fi Diagnostics");
            var vm = (WifiProfilesViewModel)main.CurrentPage;
            if (vm.RefreshCommand.ExecutionTask is { } reading) await reading;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(Descendants<WifiProfilesView>(window).Any(view => view.IsVisible) && vm.Cards.Count == 3, "Wi-Fi nav opens three fixture cards");
            var enterprise = vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name);
            Require(enterprise.NeedsAccount && !vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "First run presents account setup");
            await vm.SaveAccountCommand.ExecuteAsync(enterprise);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(fixture.CredentialsAccepted == 1 && fixture.ConnectCalls == 1 && vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "Save writes the Windows account and a protected per-profile copy before connect");
            Require(vm.Checkpoints.Count == 6 && vm.Checkpoints.All(row => row.Status == "Passed") && vm.Addresses == "192.0.2.21", "All checkpoints and assigned IP reach the Desktop from the connection service");
            Require(!vault.Contains(fixture.Adapter.Id, fixture.Cert.Name) && !vault.Contains(Guid.NewGuid(), fixture.Enterprise.Name), "Credential Manager keeps profile and adapter keys isolated");
            await vm.ShowPasswordCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name));
            Require(dialogs.RevealMatched, "Only an explicit password action retrieves the saved credential");
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Cert.Name));
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name));
            Require(dialogs.EditCalls == 1 && fixture.ConnectCalls == 3, "A saved profile reconnects without account input");
            fixture.Fail = true;
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Cert.Name));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(vm.Checkpoints[2].Status == "Failed" && vm.Addresses == "—", "An EAP failure clears old IP and shows its actual checkpoint");
            foreach (string theme in new[] { "Light", "Dark" })
            {
                provider.GetRequiredService<ThemeService>().Apply(theme);
                window.Width = 760;
                window.Height = 530;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Capture100(window, output, "WiFi-cards-" + theme, 760, 530);
                var view = Descendants<WifiProfilesView>(window).Single(element => element.IsVisible);
                ((FrameworkElement)view.FindName("Timeline")).BringIntoView();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Capture100(window, output, "WiFi-timeline-" + theme, 760, 530);
            }
            await main.PrepareForUpdateAsync();
            var settings = Directory.EnumerateFiles(Path.Combine(output, "isolated"), "*.json").Select(File.ReadAllText);
            Require(!settings.Any(json => json.Contains(WifiDialogFixture.Password, StringComparison.Ordinal)), "Fixture password stays out of the application settings");
        }
        finally
        {
            vault.Delete(fixture.Adapter.Id, fixture.Enterprise.Name);
            await main.ShutdownAsync();
        }
    }

    private sealed class WifiDialogFixture : IWifiAccountDialogs
    {
        public static string Password { get; } = Guid.NewGuid().ToString("N");
        public int EditCalls { get; private set; }
        public bool RevealMatched { get; private set; }
        public EnterpriseCredentials Edit(WifiProfile profile, bool connect) { EditCalls++; return new("fixture@example.test", Password, "", true); }
        public void Reveal(WifiProfile profile, EnterpriseCredentials credentials) => RevealMatched = credentials.Password == Password;
        public void Close() { }
    }

    private sealed class WifiProfileFixture : IWifiService, IWifiConnectionDiagnostics
    {
        public WifiAdapter Adapter { get; } = new(Guid.NewGuid(), "Fixture Wi-Fi adapter", "Disconnected");
        public WifiProfile Enterprise { get; } = new("Fixture profile", "LAB-STAFF", "4C41422D5354414646", "WPA2-Enterprise", "PEAP / MSCHAPv2", false, false, 1, "");
        public WifiProfile Cert { get; } = new("Fixture certificate", "LAB-CERT", "4C41422D43455254", "WPA2-Enterprise", "EAP-TLS (certificate)", false, true, 2, "");
        private string? _connected;
        public bool Fail { get; set; }
        public int ConnectCalls { get; private set; }
        public int CredentialsAccepted { get; private set; }
        private static AdapterIpConfiguration Ip { get; } = new(1, 0, [IPAddress.Parse("192.0.2.21")], [IPAddress.Parse("192.0.2.1")], []);

        public Task<IReadOnlyList<WifiAdapter>> GetAdaptersAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<WifiAdapter>>([Adapter]);
        public Task<WifiSnapshot> ReadAsync(Guid adapter, CancellationToken token) => Task.FromResult(new WifiSnapshot(DateTimeOffset.UtcNow,
            Adapter with { State = _connected is null ? "Disconnected" : "Connected" }, [Enterprise, Cert],
            [new(Enterprise.Ssid, Enterprise.SsidHex, Enterprise.Name, Enterprise.Security, 87, true), new(Cert.Ssid, Cert.SsidHex, Cert.Name, Cert.Security, 70, true),
             new("LAB-VISITOR", "4C41422D56495349544F52", "", "Open", 55, true)], _connected,
            _connected == Enterprise.Name ? Enterprise.Ssid : _connected == Cert.Name ? Cert.Ssid : null, null, _connected is null ? AdapterIpConfiguration.Empty : Ip));
        public Task ScanAsync(Guid adapter, CancellationToken token) => Task.CompletedTask;
        public Task SetEnterpriseCredentialsAsync(Guid adapter, string profile, EnterpriseCredentials credentials, CancellationToken token)
        {
            Require(adapter == Adapter.Id && profile == Enterprise.Name && credentials.Password == WifiDialogFixture.Password, "Only the selected fixture profile receives its account");
            CredentialsAccepted++;
            return Task.CompletedTask;
        }
        public async Task<WifiConnectionResult> ConnectWithTimelineAsync(Guid adapter, WifiProfile profile, IProgress<WifiCheckpoint> progress, CancellationToken token)
        {
            ConnectCalls++;
            await Task.Yield();
            foreach (var stage in Enum.GetValues<WifiStage>())
            {
                if (Fail && stage > WifiStage.Authentication) break;
                bool failed = Fail && stage == WifiStage.Authentication;
                progress.Report(new(stage, failed ? WifiCheckpointState.Failed : WifiCheckpointState.Passed, TimeSpan.Zero, "Fixture checkpoint"));
            }
            _connected = Fail ? null : profile.Name;
            return new(!Fail, Fail ? AdapterIpConfiguration.Empty : Ip, Fail ? "Fixture EAP failure" : "Fixture connection successful");
        }
        public Task ConnectAsync(Guid adapter, string profile, CancellationToken token) => throw new NotSupportedException();
        public Task DisconnectAsync(Guid adapter, CancellationToken token) => throw new NotSupportedException();
        public Task SaveProfileAsync(Guid adapter, string xml, bool overwrite, CancellationToken token) => throw new NotSupportedException();
        public Task DeleteProfileAsync(Guid adapter, string profile, CancellationToken token) => throw new NotSupportedException();
    }
}

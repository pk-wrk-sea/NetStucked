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
            await Capture100(window, output, "WiFi-before-sign-in", 1200, 720);
            Require(Descendants<Button>(window).Any(button => button.IsVisible && Equals(button.Content, "Sign in & connect") &&
                button.Command == vm.SaveAccountCommand && ReferenceEquals(button.CommandParameter, enterprise)), "Sign in targets the correct account and SSID");
            CheckAccountDialog(fixture.Enterprise, output);
            Require(!vm.Cards.Single(card => card.Profile == fixture.Cert).CanSaveAccount &&
                vm.Cards.Single(card => card.Profile is null).NeedsWindowsProfile,
                "Certificate and unprovisioned networks do not request a password");
            Require(enterprise.NeedsAccount && !vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "First run presents account setup");
            await vm.SaveAccountCommand.ExecuteAsync(enterprise);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(fixture.CredentialsAccepted == 1 && fixture.ConnectCalls == 1 && vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "Save writes the Windows account and a protected per-profile copy before connect");
            Require(vm.Checkpoints.Count == 6 && vm.Checkpoints.All(row => row.Status == "Passed") && vm.Addresses == "192.0.2.21", "All checkpoints and assigned IP reach the Desktop from the connection service");
            Require(!vault.Contains(fixture.Adapter.Id, fixture.Cert.Name) && !vault.Contains(Guid.NewGuid(), fixture.Enterprise.Name), "Credential Manager keeps profile and adapter keys isolated");
            await vm.ShowPasswordCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name));
            Require(dialogs.RevealMatched, "Only an explicit password action retrieves the saved credential");
            await CheckProfileSelectionAsync(window, vm, fixture, vault, dialogs, output);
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
                var view = Descendants<WifiProfilesView>(window).Single(element => element.IsVisible);
                ((ScrollViewer)view.Content).ScrollToTop();
                window.Width = 760;
                window.Height = 530;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Capture100(window, output, "WiFi-cards-" + theme, 760, 530);
                vm.ChooseProfilesCommand.Execute(null);
                await Capture100(window, output, "WiFi-picker-" + theme, 760, 530);
                vm.CancelSelectionCommand.Execute(null);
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

    private static async Task CheckProfileSelectionAsync(Window window, WifiProfilesViewModel vm, WifiProfileFixture fixture,
        WindowsWifiCredentialVault vault, WifiDialogFixture dialogs, string output)
    {
        var view = Descendants<WifiProfilesView>(window).Single(element => element.IsVisible);
        var scroll = (ScrollViewer)view.Content;
        scroll.ScrollToTop();
        var hidden = vm.Cards.Single(card => card.Profile == fixture.Enterprise);
        vm.ChooseProfilesCommand.Execute(null);
        await vm.ApplySelectionCommand.ExecuteAsync(null);
        Require(vm.IsChoosingProfiles && vm.SelectionError.Length > 0 && !vm.IsFiltered, "Empty selection keeps the original view");
        vm.CancelSelectionCommand.Execute(null);
        vm.ChooseProfilesCommand.Execute(null);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var boxes = Descendants<CheckBox>(view).Where(box => box.IsVisible).ToArray();
        Require(boxes.Length == 2, "Picker contains both Windows profiles and excludes the unsaved visitor network");
        boxes.Single(box => ((WifiProfileChoice)box.DataContext).Name == fixture.Cert.Name)
            .SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, true);
        await Capture100(window, output, "WiFi-choose", 1100, 720);
        await vm.ApplySelectionCommand.ExecuteAsync(null);
        Require(vm.IsFiltered && vm.Cards.Single().Profile == fixture.Cert && vm.CurrentLink.Contains(fixture.Enterprise.Ssid) &&
            vm.Checkpoints.Count == 6 && vm.Addresses == "192.0.2.21", "Choosing one card preserves the hidden active link, timeline and IP");
        await Capture100(window, output, "WiFi-filtered", 1100, 720);
        await vm.ScanCommand.ExecuteAsync(null);
        await vm.RefreshCommand.ExecuteAsync(null);
        Require(vm.Cards.Single().Profile == fixture.Cert, "Scan and refresh preserve the selection");
        vm.ChooseProfilesCommand.Execute(null);
        vm.ProfileChoices.Single(choice => choice.Name == fixture.Enterprise.Name).IsSelected = true;
        vm.CancelSelectionCommand.Execute(null);
        Require(vm.Cards.Single().Profile == fixture.Cert && vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name),
            "Cancel preserves the filter and a hidden profile's Windows credential");
        await vm.SaveAccountCommand.ExecuteAsync(hidden);
        Require(dialogs.EditCalls == 1 && fixture.ConnectCalls == 1, "Stale hidden cards cannot invoke an account change");

        string path = Path.Combine(output, "isolated");
        var restored = new WifiProfilesViewModel(fixture, fixture, vault, dialogs, new UserSettingsStore(path));
        await restored.RefreshCommand.ExecuteAsync(null);
        Require(restored.Cards.Single().Profile == fixture.Cert, "A fresh view model loads the same selection from disk");
        restored.SelectedAdapter = fixture.SecondAdapter;
        await Until(() => !restored.IsBusy);
        Require(!restored.IsFiltered && restored.Cards.Count == 3, "An adapter with the same profile names starts unfiltered");
        restored.SelectedAdapter = fixture.Adapter;
        await Until(() => !restored.IsBusy);
        Require(restored.Cards.Single().Profile == fixture.Cert, "Returning to the first adapter restores its filter");
        fixture.OmitCert = true;
        await restored.RefreshCommand.ExecuteAsync(null);
        Require(restored.Cards.Count == 0 && restored.IsFiltered && restored.FilterSummary.Length > 0,
            "A missing selection never exposes other cards");
        restored.ChooseProfilesCommand.Execute(null);
        Require(restored.ProfileChoices.Single(choice => choice.IsSelected).Name == fixture.Cert.Name, "Missing selection is still editable");
        restored.CancelSelectionCommand.Execute(null);
        fixture.OmitCert = false;
        await restored.RefreshCommand.ExecuteAsync(null);
        Require(restored.Cards.Single().Profile == fixture.Cert, "A returning profile becomes visible again");
        vm.ChooseProfilesCommand.Execute(null);
        foreach (var choice in vm.ProfileChoices) choice.IsSelected = true;
        await vm.ApplySelectionCommand.ExecuteAsync(null);
        Require(vm.Cards.Count == 2 && vm.Cards.All(card => card.Profile is not null), "Multiple selections show only the chosen profiles");
        await vm.ShowAllCommand.ExecuteAsync(null);
        Require(!vm.IsFiltered && vm.Cards.Count == 3 && !new UserSettingsStore(path).Preferences.VisibleWifiProfiles.ContainsKey(fixture.Adapter.Id),
            "Show all restores nearby networks and clears the saved filter");

        // A file cannot be a settings directory. Exercise persistence failure without touching user data.
        var blocked = new UserSettingsStore(Path.Combine(path, "settings.json"));
        var unableToSave = new WifiProfilesViewModel(fixture, fixture, vault, dialogs, blocked);
        await unableToSave.RefreshCommand.ExecuteAsync(null);
        unableToSave.ChooseProfilesCommand.Execute(null);
        unableToSave.ProfileChoices.First().IsSelected = true;
        await unableToSave.ApplySelectionCommand.ExecuteAsync(null);
        Require(unableToSave.IsChoosingProfiles && unableToSave.SelectionError.Length > 0 && !unableToSave.IsFiltered &&
            unableToSave.Cards.Count == 3 && blocked.Preferences.VisibleWifiProfiles.Count == 0,
            "A failed save preserves the previous view and rolls back preferences");
    }

    private static void CheckAccountDialog(WifiProfile profile, string output)
    {
        Exception? error = null;
        var dialogs = new WifiAccountDialogs();
        Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                var window = Application.Current.Windows.Cast<Window>().Single(w => w.Title == "Wi-Fi account");
                var root = (FrameworkElement)window.Content;
                var account = Descendants<TextBox>(root).Single();
                var password = Descendants<PasswordBox>(root).Single();
                Require(!Descendants<ComboBox>(root).Any(), "Account dialog has only username and password fields");
                var save = Descendants<Button>(root).Single(b => b.IsDefault);
                Require(!save.IsEnabled, "Empty credentials cannot be submitted");
                window.UpdateLayout();
                var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth),
                    (int)Math.Ceiling(window.ActualHeight), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(window);
                var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using (var file = File.Create(Path.Combine(output, "WiFi-account.png"))) png.Save(file);
                account.Text = @"LAB\";
                password.Password = WifiDialogFixture.Password;
                Require(!save.IsEnabled, "Domain alone does not enable submission");
                account.Text = @"LAB\staff";
                Require(save.IsEnabled, "Domain-qualified username enables submission");
                save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            catch (Exception ex) { error = ex; dialogs.Close(); }
        }));
        var result = dialogs.Edit(profile, true);
        if (error is not null) throw error;
        Require(result is { Domain: "LAB", Username: "staff" } && result.Password == WifiDialogFixture.Password,
            "Actual account dialog submits the domain and username from one field");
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
        public WifiAdapter SecondAdapter { get; } = new(Guid.NewGuid(), "Second Wi-Fi adapter", "Disconnected");
        public WifiProfile Enterprise { get; } = new("Fixture profile", "LAB-STAFF", "4C41422D5354414646", "WPA2-Enterprise", "PEAP / MSCHAPv2", false, false, 1, "")
            { SupportsUserPassword = true, Cipher = "AES" };
        public WifiProfile Cert { get; } = new("Fixture certificate", "LAB-CERT", "4C41422D43455254", "WPA2-Enterprise", "EAP-TLS (certificate)", false, true, 2, "");
        private string? _connected;
        public bool Fail { get; set; }
        public bool OmitCert { get; set; }
        public int ConnectCalls { get; private set; }
        public int CredentialsAccepted { get; private set; }
        private static AdapterIpConfiguration Ip { get; } = new(1, 0, [IPAddress.Parse("192.0.2.21")], [IPAddress.Parse("192.0.2.1")], []);

        public Task<IReadOnlyList<WifiAdapter>> GetAdaptersAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<WifiAdapter>>([Adapter, SecondAdapter]);
        public Task<WifiSnapshot> ReadAsync(Guid adapter, CancellationToken token) => Task.FromResult(new WifiSnapshot(DateTimeOffset.UtcNow,
            (adapter == Adapter.Id ? Adapter : SecondAdapter) with { State = _connected is null ? "Disconnected" : "Connected" },
            OmitCert ? [Enterprise] : [Enterprise, Cert],
            [new(Enterprise.Ssid, Enterprise.SsidHex, Enterprise.Name, Enterprise.Security, 87, true), new(Cert.Ssid, Cert.SsidHex, Cert.Name, Cert.Security, 70, true),
             new("LAB-VISITOR", "4C41422D56495349544F52", "", "Open", 55, true)], _connected,
            _connected == Enterprise.Name ? Enterprise.Ssid : _connected == Cert.Name ? Cert.Ssid : null, null, _connected is null ? AdapterIpConfiguration.Empty : Ip));
        public Task ScanAsync(Guid adapter, CancellationToken token) => Task.CompletedTask;
        public Task SetEnterpriseCredentialsAsync(Guid adapter, WifiProfile profile, EnterpriseCredentials credentials, CancellationToken token)
        {
            Require(adapter == Adapter.Id && profile == Enterprise && credentials.Password == WifiDialogFixture.Password, "Only the selected fixture profile receives its account");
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

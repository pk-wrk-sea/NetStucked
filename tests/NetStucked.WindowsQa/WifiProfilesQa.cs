using System.Diagnostics;
using System.IO;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Documents;
using System.Windows.Input;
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
            var history = provider.GetRequiredService<WifiHistory>();
            history.Start();
            await Until(() => fixture.Receive is not null);
            Require(!provider.GetRequiredService<Lazy<WifiProfilesViewModel>>().IsValueCreated, "Wi-Fi reads stay lazy at startup");
            main.NavigateCommand.Execute("Wi-Fi Diagnostics");
            var vm = (WifiProfilesViewModel)main.CurrentPage;
            if (vm.RefreshCommand.ExecutionTask is { } reading) await reading;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(Descendants<WifiProfilesView>(window).Any(view => view.IsVisible) && vm.Cards.Count == 3, "Wi-Fi nav opens three fixture cards");
            var enterprise = vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name);
            Require(Descendants<Button>(window).Count(b => b.IsVisible && b.Command == vm.ShowInfoCommand &&
                b.CommandParameter is WifiCard) == 3, "Every card has its own Info action");
            await vm.ShowInfoCommand.ExecuteAsync(vm.Cards.Single(c => c.NeedsWindowsProfile));
            Require(vm.Info is { HasData: false, CanCompare: false }, "Nearby network has no borrowed IP or history");
            vm.CloseInfoCommand.Execute(null);
            await Capture100(window, output, "WiFi-before-sign-in", 1200, 720);
            Require(Descendants<Button>(window).Any(button => button.IsVisible && Equals(button.Content, "Change User/Pass") &&
                button.Command == vm.SaveAccountCommand && ReferenceEquals(button.CommandParameter, enterprise)), "Sign in targets the correct account and SSID");
            CheckAccountDialog(fixture.Enterprise, output);
            Require(!vm.Cards.Single(card => card.Profile == fixture.Cert).CanSaveAccount &&
                vm.Cards.Single(card => card.Profile is null).NeedsWindowsProfile,
                "Certificate and unprovisioned networks do not request a password");
            Require(enterprise.NeedsAccount && !vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "First run presents account setup");
            await vm.SaveAccountCommand.ExecuteAsync(enterprise);
            Require(fixture.ConnectCalls == 0, "Editing an account does not connect");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var active = vm.Cards.Single(c => c.Profile == fixture.Enterprise);
            var tile = Descendants<Button>(window).Single(b => b.Command == vm.ConnectCommand && ReferenceEquals(b.CommandParameter, active));
            Require(tile.IsEnabled && tile.IsVisible, "Profile button is actionable");
            Require(tile.InputHitTest(new Point(14, 13)) is not null && tile.ActualHeight > 80,
                "The profile header and body share a full-size button");
            var peer = new System.Windows.Automation.Peers.ButtonAutomationPeer(tile);
            ((System.Windows.Automation.Provider.IInvokeProvider)peer).Invoke();
            await Until(() => vm.ConnectCommand.ExecutionTask is not null);
            await vm.ConnectCommand.ExecutionTask!;
            Require(vm.Info?.Selected?.Attempt.Measurements?.Status == "Internet connected" &&
                vm.Info.Table.Count == 9 && vm.Info.Table.Any(row => row.Extra.Contains("5/5")) &&
                vm.Info.Steps.Any(row => row.Title.Contains("802.1X")), "Selected snapshot contains IP and ping data");
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(fixture.CredentialsAccepted == 1 && fixture.ConnectCalls == 1 && vault.Contains(fixture.Adapter.Id, fixture.Enterprise.Name), "Save writes the Windows account and a protected per-profile copy before connect");
            Require(vm.Checkpoints.Count == 6 && vm.Checkpoints.All(row => row.Status == "Passed") && vm.Addresses == "192.0.2.21", "All checkpoints and assigned IP reach the Desktop from the connection service");
            Require(!vault.Contains(fixture.Adapter.Id, fixture.Cert.Name) && !vault.Contains(Guid.NewGuid(), fixture.Enterprise.Name), "Credential Manager keeps profile and adapter keys isolated");
            dialogs.RevealRequested = true;
            await vm.SaveAccountCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name));
            dialogs.RevealRequested = false;
            Require(dialogs.RevealMatched, "Only an explicit password action retrieves the saved credential");
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(c => c.Profile == fixture.Enterprise));
            Require(fixture.ConnectCalls == 1, "Clicking the active card opens details without reconnecting");
            Require(vm.Info is { Attempts.Count: 2, Selected.Current: true, Baseline.Current: false } &&
                vm.Info.Address.First().Value == "192.0.2.21", "Current values and one saved attempt remain separate");
            vm.Info!.Selected = vm.Info.Attempts.Last();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var panel = Descendants<WifiInfoView>(window).Single(v => v.IsVisible);
            var tabs = Descendants<TabControl>(panel).Single();
            panel.BringIntoView();
            await Capture100(window, output, "WiFi-info-IP", 1130, 765);
            Require(Descendants<TextBox>(panel).Any(box => box.IsVisible && box.Text == "802.1X / EAP" && box.IsReadOnly),
                "Checkpoint text supports selection");
            var network = Descendants<WifiTextTable>(panel).Single(t => t.IsVisible);
            Require(!Descendants<Button>(panel).Any(b => b.Content is string label && label.StartsWith("Copy")),
                "Network info has no copy buttons");
            var rows = ((Table)network.Document.Blocks.FirstBlock!).RowGroups[0].Rows;
            var ip = (Run)((Paragraph)rows[3].Cells[1].Blocks.FirstBlock!).Inlines.FirstInline!;
            TextPointer AtCharacter(int offset)
            {
                var bounds = ip.ContentStart.GetPositionAtOffset(offset)!.GetCharacterRect(LogicalDirection.Forward);
                return network.GetPositionFromPoint(new Point(bounds.Left, bounds.Top + bounds.Height / 2), true)!;
            }
            network.Selection.Select(AtCharacter(0), AtCharacter(5));
            Require(ReadCopy(network) == "192.0", "Select and copy partial IP text");
            network.Selection.Select(rows[3].Cells[0].ContentStart, rows[5].Cells[1].ContentEnd);
            var multi = ReadCopy(network);
            Require(multi.Contains("IPv4 Address") && multi.Contains("192.0.2.1") && multi.Contains("Avg") && multi.Contains("5/5"),
                "Select across network rows including latency");
            network.SelectAll();
            var all = ReadCopy(network);
            Require(all.Contains("Internet connected") && all.Contains("1.1.1.1") && !all.Contains(WifiDialogFixture.Password),
                "Copy includes Internet status and excludes credentials");
            network.Selection.Select(ip.ContentStart, ip.ContentStart);
            provider.GetRequiredService<ThemeService>().Apply("Dark");
            tabs.SelectedIndex = 1;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            panel.BringIntoView();
            await Capture100(window, output, "WiFi-info-adapter", 1130, 765);
            Require(Descendants<WifiTextTable>(panel).Count(t => t.IsVisible && t.IsReadOnly) == 2, "Adapter tables support selection");
            tabs.SelectedIndex = 3;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(Descendants<WifiTextTable>(panel).Count(t => t.IsVisible && t.IsReadOnly) == 2, "IP and DHCP support selection");
            provider.GetRequiredService<ThemeService>().Apply("Light");
            vm.CloseInfoCommand.Execute(null);
            await CheckProfileSelectionAsync(window, vm, fixture, vault, dialogs, output);
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Cert.Name));
            fixture.HideDetails = true;
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Enterprise.Name));
            fixture.HideDetails = false;
            var fallback = (await history.ReadAsync(WifiNetworkKey.For(fixture.Adapter.Id, fixture.Enterprise), default)).First();
            Require(fallback.Details is { IPv4: "192.0.2.21", Bssid.Length: 0 }, "Unavailable adapter details preserve only verified timeline IP data");
            Require(dialogs.EditCalls == 1 && fixture.ConnectCalls == 3, "A saved profile reconnects without account input");
            fixture.Fail = true;
            await vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(card => card.Profile?.Name == fixture.Cert.Name));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(vm.Checkpoints[2].Status == "Failed" && vm.Addresses == "—", "An EAP failure clears old IP and shows its actual checkpoint");
            await vm.ShowInfoCommand.ExecuteAsync(vm.Cards.Single(c => c.Profile == fixture.Cert));
            var info = vm.Info!;
            Require(info is { Attempts.Count: 2, Selected.Outcome: "802.1X failed", Baseline.Outcome: "Connected + IP" } &&
                info.Differences.Any(d => d is { Changed: true, Name: "IPv4 address", Selected: "—", Reference: "192.0.2.21" }),
                "Failed attempt defaults to previous success and highlights missing IP without duplicating the Windows event");
            Require(info.Differences.Any(d => d.Name == "Gateway ping" && d.Changed && d.Reference.Contains("5/5")) &&
                info.Differences.Any(d => d.Name == "Internet" && d.Reference == "Internet connected"),
                "Comparison includes ping counts and Internet state");
            tabs.SelectedIndex = 2;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(info.Differences.Any(row => row.Name == "802.1X / EAP" && row.Changed) &&
                info.Selected!.Attempt.Checkpoints.Last().ObservedDuration == TimeSpan.FromMilliseconds(1950),
                "802.1X comparison measures between the observed start and failure events");
            panel.BringIntoView(new Rect(0, 0, 1, 610));
            await Capture100(window, output, "WiFi-info-compare", 1130, 765);
            var comparison = Descendants<WifiTextTable>(panel).Single(t => t.IsVisible);
            comparison.SelectAll();
            Require(ReadCopy(comparison).Contains("Gateway ping") &&
                !Descendants<Button>(panel).Any(b => b.Content is string label && label.StartsWith("Copy")),
                "Comparison supports selection without copy buttons");
            var selectors = Descendants<ComboBox>(panel).Where(b => b.IsVisible).ToArray();
            Require(selectors.Length == 2 && selectors[1].SelectedItem == info.Baseline, "Compare displays a preselected historical reference");
            selectors[0].SetCurrentValue(ComboBox.SelectedIndexProperty, 1);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(info.Selected == info.Attempts.Last() && info.Baseline == info.Attempts.First() &&
                selectors[1].SelectedItem == info.Baseline && info.Steps.Count == 6, "Switching historical attempt refreshes both sides");
            Require(comparison.Selection.IsEmpty, "Changing snapshots clears previous selection");
            await Capture100(window, output, "WiFi-info-narrow", 760, 530);
            vm.CloseInfoCommand.Execute(null);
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
            fixture.Emit(fixture.Enterprise, 0);
            var key = WifiNetworkKey.For(fixture.Adapter.Id, fixture.Enterprise);
            for (int n = 0; n < 100 && (await history.ReadAsync(key, default)).Count < 3; n++) await Task.Delay(50);
            fixture.Emit(fixture.Enterprise, 0x1234);
            for (int n = 0; n < 100 && (await history.ReadAsync(key, default)).Count < 4; n++) await Task.Delay(50);
            await vm.ShowInfoCommand.ExecuteAsync(vm.Cards.Single(c => c.Profile == fixture.Enterprise));
            tabs.SelectedIndex = 2;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var reference = Descendants<ComboBox>(panel).Single(b => b.IsVisible && b.Items.Count == 3);
            reference.SetCurrentValue(ComboBox.SelectedIndexProperty, 2);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Require(vm.Info!.Baseline == vm.Info.Attempts.Last() && vm.Info.Baseline.Attempt.Source == "NetStucked",
                "Reference selector compares a Windows event with an older app connection");
            vm.CloseInfoCommand.Execute(null);
            await main.PrepareForUpdateAsync();
            Require(fixture.Receive is not null, "Passive history remains available if update handoff is cancelled");
            await history.StopAsync();
            var persisted = await new WifiHistoryStore(new UserSettingsStore(Path.Combine(output, "isolated"))).ReadAsync(key, default);
            Require(fixture.Receive is null && persisted.Count == 4 &&
                persisted[0] is { Source: "Windows", Outcome: WifiOutcome.Failed, Details: null } &&
                persisted[1] is { Source: "Windows", Outcome: WifiOutcome.Connected, Details.IPv4: "192.0.2.21", Checkpoints.Length: 0 },
                "Passive completions survive reload, disconnect the listener and never invent an app trace");
            fixture.WaitForStop = true;
            var observing = vm.ConnectCommand.ExecuteAsync(vm.Cards.Single(c => c.Profile == fixture.Cert));
            await Until(() => vm.Checkpoints.Any(c => c.State == WifiCheckpointState.Running));
            vm.StopObservationCommand.Execute(null);
            await observing;
            var stopped = (await history.ReadAsync(WifiNetworkKey.For(fixture.Adapter.Id, fixture.Cert), default)).First();
            Require(stopped is { Outcome: WifiOutcome.Stopped, Details: null } && stopped.Checkpoints.Last().State == WifiCheckpointState.Unknown,
                "Stopping an observation saves the partial trace without a false failure");
            fixture.WithPersonal = true;
            await vm.RefreshCommand.ExecuteAsync(null);
            var personal = vm.Cards.Single(c => c.Profile == fixture.Personal);
            Require(!personal.Connectable, "Offline personal profile is still editable");
            int calls = fixture.ConnectCalls;
            await vm.SaveAccountCommand.ExecuteAsync(personal);
            Require(fixture.PersonalSaved && fixture.ConnectCalls == calls && !vault.Contains(fixture.Adapter.Id, fixture.Personal.Name),
                "PSK change writes only the selected WLAN profile without connecting or making a vault copy");
            CheckAccountDialog(fixture.Personal, output);
            var settings = Directory.EnumerateFiles(Path.Combine(output, "isolated"), "*.json").Select(File.ReadAllText);
            Require(!settings.Any(json => json.Contains(WifiDialogFixture.Password, StringComparison.Ordinal) ||
                json.Contains("fixture@example.test", StringComparison.Ordinal)), "Account and password stay out of settings and Wi-Fi history");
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
        var reloaded = new UserSettingsStore(path);
        await using var history = new WifiHistory(fixture, new(reloaded));
        var restored = new WifiProfilesViewModel(fixture, fixture, vault, dialogs, reloaded, history);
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
        var unableToSave = new WifiProfilesViewModel(fixture, fixture, vault, dialogs, blocked, history);
        await unableToSave.RefreshCommand.ExecuteAsync(null);
        unableToSave.ChooseProfilesCommand.Execute(null);
        unableToSave.ProfileChoices.First().IsSelected = true;
        await unableToSave.ApplySelectionCommand.ExecuteAsync(null);
        Require(unableToSave.IsChoosingProfiles && unableToSave.SelectionError.Length > 0 && !unableToSave.IsFiltered &&
            unableToSave.Cards.Count == 3 && blocked.Preferences.VisibleWifiProfiles.Count == 0,
            "A failed save preserves the previous view and rolls back preferences");
    }

    // Exercise WPF's native Copy path but cancel the write before it touches the system clipboard.
    private static string ReadCopy(WifiTextTable table)
    {
        string? value = null;
        void Inspect(object sender, DataObjectCopyingEventArgs args)
        {
            args.CancelCommand();
            value = args.DataObject.GetData(DataFormats.UnicodeText) as string;
        }
        DataObject.AddCopyingHandler(table, Inspect);
        try
        {
            Require(table.IsReadOnly && table.Cursor == Cursors.IBeam &&
                ApplicationCommands.Copy.CanExecute(null, table), "Selected table text enables native copy");
            ApplicationCommands.Copy.Execute(null, table);
            return value ?? throw new InvalidOperationException("Missing selected text");
        }
        finally { DataObject.RemoveCopyingHandler(table, Inspect); }
    }

    private static void CheckAccountDialog(WifiProfile profile, string output)
    {
        Exception? error = null;
        var dialogs = new WifiAccountDialogs();
        Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                var window = Application.Current.Windows.Cast<Window>().Single(w => w.Title == "Change User/Pass");
                var root = (FrameworkElement)window.Content;
                if (profile.Personal)
                {
                    Require(!Descendants<TextBox>(root).Any(), "Personal password dialog has no username");
                    var secret = Descendants<PasswordBox>(root).Single();
                    var submit = Descendants<Button>(root).Single(b => b.IsDefault);
                    secret.Password = "short";
                    Require(!submit.IsEnabled, "Invalid PSK cannot be submitted");
                    secret.Password = WifiDialogFixture.Password;
                    submit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    return;
                }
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
        var result = dialogs.Edit(profile, false);
        if (error is not null) throw error;
        if (profile.Personal)
        {
            Require(result is { Username.Length: 0 } && result.Password == WifiDialogFixture.Password, "Password only submission");
            return;
        }
        Require(result is { Domain: "LAB", Username: "staff" } && result.Password == WifiDialogFixture.Password,
            "Actual account dialog submits the domain and username from one field");
    }

    private sealed class WifiDialogFixture : IWifiAccountDialogs
    {
        public static string Password { get; } = Guid.NewGuid().ToString("N");
        public int EditCalls { get; private set; }
        public bool RevealRequested { get; set; }
        public bool RevealMatched { get; private set; }
        public EnterpriseCredentials? Edit(WifiProfile profile, bool canReveal)
        {
            if (RevealRequested && canReveal) return null;
            EditCalls++;
            return new("fixture@example.test", Password, "", true);
        }
        public void Reveal(WifiProfile profile, EnterpriseCredentials credentials) => RevealMatched = credentials.Password == Password;
        public void Close() { }
    }

    private sealed class WifiProfileFixture : IWifiService, IWifiConnectionDiagnostics, IWifiInfoSource
    {
        public volatile Action<WifiLinkEvent>? Receive;
        private sealed class Registration(WifiProfileFixture fixture) : IDisposable
        {
            public void Dispose() => fixture.Receive = null;
        }
        public IDisposable Subscribe(Action<WifiLinkEvent> receive)
        {
            Receive = receive;
            return new Registration(this);
        }
        public void Emit(WifiProfile profile, uint reason)
        {
            _connected = reason == 0 ? profile.Name : null;
            Receive?.Invoke(new(Adapter.Id, profile.Name, profile.SsidHex, DateTimeOffset.Now, reason, false));
        }
        public Task<WifiLinkInfo?> GetDetailsAsync(WifiNetworkKey key, CancellationToken token) =>
            Task.FromResult<WifiLinkInfo?>(HideDetails || key.Adapter != Adapter.Id || key.Profile != _connected ? null : new()
            {
                Host = "LAB-CLIENT", Adapter = "Fixture Wi-Fi adapter", Interface = "Wi-Fi · ifIndex 7",
                ClientMac = "02:00:00:01:02:03", Bssid = "02:00:00:AA:BB:CC", Signal = 87,
                Radio = "802.11ax", BandChannel = "5 GHz · Ch 36", Rates = "866 / 780 Mbps",
                IPv4 = "192.0.2.21", Mask = "255.255.255.0 (/24)", Gateway = "192.0.2.1",
                IPv6 = "2001:db8::21/64", LinkLocal = "fe80::21%7/64", DhcpEnabled = true, AddressSource = "DHCP",
                DhcpServer = "192.0.2.2", Obtained = DateTimeOffset.Now, Expires = DateTimeOffset.Now.AddHours(8),
                Dns = "192.0.2.53, 192.0.2.54", Suffix = "lab.example.test", HasUsableAddress = true
            });
        public WifiAdapter Adapter { get; } = new(Guid.NewGuid(), "Fixture Wi-Fi adapter", "Disconnected");
        public WifiAdapter SecondAdapter { get; } = new(Guid.NewGuid(), "Second Wi-Fi adapter", "Disconnected");
        public WifiProfile Enterprise { get; } = new("Fixture profile", "LAB-STAFF", "4C41422D5354414646", "WPA2-Enterprise", "PEAP / MSCHAPv2", false, false, 1, "")
            { SupportsUserPassword = true, Cipher = "AES" };
        public bool WithPersonal { get; set; }
        public bool PersonalSaved { get; private set; }
        public WifiProfile Personal { get; } = new("Lab Home", "LAB-HOME", "4C41422D484F4D45", "WPA3-Personal", "—", false, false, 3, "");
        public Task ChangePersonalKeyAsync(Guid adapter, WifiProfile profile, string password, CancellationToken token)
        {
            PersonalSaved = adapter == Adapter.Id && profile == Personal && password == WifiDialogFixture.Password;
            return Task.CompletedTask;
        }
        public WifiProfile Cert { get; } = new("Fixture certificate", "LAB-CERT", "4C41422D43455254", "WPA2-Enterprise", "EAP-TLS (certificate)", false, true, 2, "");
        private string? _connected;
        public bool Fail { get; set; }
        public bool WaitForStop { get; set; }
        public bool HideDetails { get; set; }
        public bool OmitCert { get; set; }
        public int ConnectCalls { get; private set; }
        public int CredentialsAccepted { get; private set; }
        private static AdapterIpConfiguration Ip { get; } = new(1, 0, [IPAddress.Parse("192.0.2.21")], [IPAddress.Parse("192.0.2.1")], []);

        public Task<IReadOnlyList<WifiAdapter>> GetAdaptersAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<WifiAdapter>>([Adapter, SecondAdapter]);
        public Task<WifiSnapshot> ReadAsync(Guid adapter, CancellationToken token) => Task.FromResult(new WifiSnapshot(DateTimeOffset.UtcNow,
            (adapter == Adapter.Id ? Adapter : SecondAdapter) with { State = _connected is null ? "Disconnected" : "Connected" },
            WithPersonal ? [Enterprise, Cert, Personal] : OmitCert ? [Enterprise] : [Enterprise, Cert],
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
            if (WaitForStop)
            {
                progress.Report(new(WifiStage.Request, WifiCheckpointState.Running, TimeSpan.Zero, "Waiting"));
                await Task.Delay(TimeSpan.FromSeconds(10), token);
            }
            foreach (var stage in Enum.GetValues<WifiStage>())
            {
                if (Fail && stage > WifiStage.Authentication) break;
                bool failed = Fail && stage == WifiStage.Authentication;
                if (stage == WifiStage.Authentication)
                    progress.Report(new(stage, WifiCheckpointState.Running, TimeSpan.FromMilliseconds(450), "Fixture EAP started"));
                progress.Report(new(stage, failed ? WifiCheckpointState.Failed : WifiCheckpointState.Passed,
                    TimeSpan.FromMilliseconds(failed ? 2400 : 70 + (int)stage * 330), "Fixture checkpoint"));
            }
            Emit(profile, Fail ? 0x1234u : 0);
            return new(!Fail, Fail ? AdapterIpConfiguration.Empty : Ip, Fail ? "Fixture EAP failure" : "Fixture connection successful")
            {
                Measurements = Fail ? null : new("203.0.113.4", new("192.0.2.1", 5, 5, 2),
                    new("192.0.2.3", 5, 4, 12), new("1.1.1.1", 5, 5, 8))
            };
        }
        public Task ConnectAsync(Guid adapter, string profile, CancellationToken token) => throw new NotSupportedException();
        public Task DisconnectAsync(Guid adapter, CancellationToken token) => throw new NotSupportedException();
        public Task SaveProfileAsync(Guid adapter, string xml, bool overwrite, CancellationToken token) => throw new NotSupportedException();
        public Task DeleteProfileAsync(Guid adapter, string profile, CancellationToken token) => throw new NotSupportedException();
    }
}

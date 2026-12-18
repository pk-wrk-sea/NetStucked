using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Core;
using NetStucked.Desktop.Services;
using NetStucked.Infrastructure;

namespace NetStucked.Desktop.ViewModels;

public sealed partial class WifiProfilesViewModel(IWifiService wifi, IWifiConnectionDiagnostics diagnostics,
    IWifiCredentialVault vault, IWifiAccountDialogs dialogs, UserSettingsStore store, WifiHistory history) : ObservableObject
{
    [ObservableProperty] private WifiInfoViewModel? _info;
    [ObservableProperty] private string _historyWarning = "";
    [ObservableProperty] private IReadOnlyList<WifiAdapter> _adapters = [];
    [ObservableProperty] private WifiAdapter? _selectedAdapter;
    [ObservableProperty] private IReadOnlyList<WifiCard> _cards = [];
    private IReadOnlyList<WifiCard> _allCards = [];
    [ObservableProperty] private bool _isChoosingProfiles;
    [ObservableProperty] private bool _isFiltered;
    [ObservableProperty] private string _filterSummary = "";
    [ObservableProperty] private IReadOnlyList<WifiProfileChoice> _profileChoices = [];
    [ObservableProperty] private string _selectionError = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _status = "Reading Windows Wi-Fi adapters…";
    [ObservableProperty] private string _currentLink = "—";
    [ObservableProperty] private string _notice = "";
    [ObservableProperty] private string _attemptTitle = "Click an available profile to connect.";
    [ObservableProperty] private string _attemptResult = "";
    [ObservableProperty] private string _addresses = "—";
    [ObservableProperty] private string _gateways = "—";
    [ObservableProperty] private string _dnsServers = "—";
    [ObservableProperty] private bool _hasAttempt;
    public ObservableCollection<WifiCheckpointRow> Checkpoints { get; } = [];
    private Task _operation = Task.CompletedTask;
    private CancellationTokenSource? _operationCancellation;
    private bool _selectingAdapter;

    internal void Activate()
    {
        if (IsChoosingProfiles && !IsBusy) CancelSelection();
        RefreshCommand.Execute(null);
    }

    partial void OnSelectedAdapterChanged(WifiAdapter? value)
    {
        if (_selectingAdapter) return;
        ClearAdapter();
        _ = RunAsync(token => ReadCardsAsync(value, token));
    }

    private void ClearAdapter()
    {
        ResetAttempt();
        CancelSelection();
        SetCards([]);
        CurrentLink = "—";
        Notice = "";
        SetIp(AdapterIpConfiguration.Empty);
    }

    private HashSet<string>? SelectedNames => SelectedAdapter is { } adapter
        ? store.Preferences.VisibleWifiProfiles.GetValueOrDefault(adapter.Id) : null;

    private void SetCards(IReadOnlyList<WifiCard> all)
    {
        Info = null;
        HistoryWarning = history.Warning;
        _allCards = all;
        var names = SelectedNames;
        IsFiltered = names is not null;
        Cards = names is null ? all : all.Where(card => card.Profile is { } profile && names.Contains(profile.Name)).ToArray();
        FilterSummary = names is null ? "" : Cards.Count == 0
            ? "No selected profiles reported by Windows. Choose profiles or show all."
            : $"Selected profiles · {Cards.Count} shown" + (names.Count > Cards.Count ? $" · {names.Count - Cards.Count} missing" : "");
        ChooseProfilesCommand.NotifyCanExecuteChanged();
    }

    private bool CanChooseProfiles() => IsFiltered || _allCards.Any(card => card.Profile is not null);

    [RelayCommand(CanExecute = nameof(CanChooseProfiles))]
    private void ChooseProfiles()
    {
        Info = null;
        var selected = SelectedNames;
        var profiles = _allCards.Where(card => card.Profile is not null).DistinctBy(card => card.Profile!.Name)
            .ToDictionary(card => card.Profile!.Name, StringComparer.Ordinal);
        // Keep previously selected names editable even if Windows omits them in this snapshot.
        ProfileChoices = profiles.Keys.Union(selected ?? [], StringComparer.Ordinal)
            .Select(name => new WifiProfileChoice(name, profiles.GetValueOrDefault(name), selected?.Contains(name) == true,
                () => SelectionError = ""))
            .OrderBy(choice => choice.Label, StringComparer.CurrentCulture).ToArray();
        SelectionError = "";
        IsChoosingProfiles = true;
    }

    [RelayCommand]
    private void CancelSelection()
    {
        ProfileChoices = [];
        IsChoosingProfiles = false;
        SelectionError = "";
    }

    [RelayCommand]
    private Task ApplySelectionAsync()
    {
        var names = ProfileChoices.Where(choice => choice.IsSelected).Select(choice => choice.Name).ToHashSet(StringComparer.Ordinal);
        if (names.Count is > 0 and <= 1024) return SaveSelectionAsync(names);
        SelectionError = names.Count == 0 ? "Select at least one profile." : "Select up to 1,024 profiles.";
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task ShowAllAsync() => SaveSelectionAsync(null);

    private Task SaveSelectionAsync(HashSet<string>? names) => RunAsync(async token =>
    {
        if (SelectedAdapter is not { } adapter) return;
        var filters = store.Preferences.VisibleWifiProfiles;
        var previous = SelectedNames;
        if (names is null) filters.Remove(adapter.Id);
        else filters[adapter.Id] = names;
        try { await store.SaveAsync(token); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException)
        {
            if (previous is null) filters.Remove(adapter.Id);
            else filters[adapter.Id] = previous;
            SelectionError = "Could not save the profile selection. Your previous view is unchanged.";
            return;
        }
        CancelSelection();
        SetCards(_allCards);
    });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task RefreshAsync() => RunAsync(async token =>
    {
        ResetAttempt();
        Status = "Reading Windows Wi-Fi…";
        var reported = await wifi.GetAdaptersAsync(token);
        var selected = reported.FirstOrDefault(adapter => adapter.Id == SelectedAdapter?.Id) ??
            reported.FirstOrDefault(adapter => adapter.State == "Connected") ?? reported.FirstOrDefault();
        bool changed = SelectedAdapter?.Id != selected?.Id;
        _selectingAdapter = true;
        try { Adapters = reported; SelectedAdapter = selected; }
        finally { _selectingAdapter = false; }
        if (changed) ClearAdapter();
        await ReadCardsAsync(selected, token);
    });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunAsync(async token =>
    {
        if (SelectedAdapter is not { } adapter) return;
        ResetAttempt();
        Status = "Waiting for a Windows Wi-Fi scan…";
        try { await wifi.ScanAsync(adapter.Id, token); }
        catch (Exception ex) when (ex is InvalidOperationException or TimeoutException)
        {
            await ReadCardsAsync(adapter, token);
            Status = "Scan unavailable. " + ex.Message;
            return;
        }
        await ReadCardsAsync(adapter, token);
    });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ConnectAsync(WifiCard? card)
    {
        if (card is null || IsBusy || !Cards.Contains(card)) return Task.CompletedTask;
        if (card.Connected) return ShowInfoAsync(card);
        if (card.NeedsWindowsProfile) { OpenWindowsWifi(); return Task.CompletedTask; }
        return RunAsync(async token =>
        {
            if (SelectedAdapter is { } adapter && card is { Connectable: true, Profile: { } profile })
                await ConnectCoreAsync(adapter, profile, token);
        });
    }

    [RelayCommand]
    private Task RecheckAsync() => RunAsync(async token =>
    {
        if (SelectedAdapter is not { } adapter || Info?.Card is not { Connected: true, Profile: { } profile }) return;
        var fresh = await wifi.ReadAsync(adapter.Id, token);
        if (fresh.ConnectedProfile != profile.Name) { await ReadCardsAsync(adapter, token); return; }
        await ConnectCoreAsync(adapter, profile, token, true);
    });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SaveAccountAsync(WifiCard? card) => RunAsync(async token =>
    {
        if (SelectedAdapter is not { } adapter || card is not { Profile: { } profile } || !Cards.Contains(card)) return;
        if (!profile.CanEdit)
        {
            Status = "This Windows profile uses managed, certificate or unsupported authentication. Check Windows Wi-Fi settings or contact IT.";
            return;
        }
        var credentials = dialogs.Edit(profile, card.HasSavedAccount);
        if (credentials is null)
        {
            if (dialogs.RevealRequested) await RevealAsync(card, token);
            return;
        }
        Status = "Saving changes in Windows…";
        if (profile.Personal) await wifi.ChangePersonalKeyAsync(adapter.Id, profile, credentials.Password, token);
        else await SaveCoreAsync(adapter.Id, profile, credentials, token);
        await ReadCardsAsync(adapter, token);
        Status = $"Saved changes for {profile.Name}. They apply on the next connection.";
    });

    private async Task SaveCoreAsync(Guid adapter, WifiProfile profile, EnterpriseCredentials credentials, CancellationToken token)
    {
        try { await wifi.SetEnterpriseCredentialsAsync(adapter, profile, credentials, token); }
        catch (InvalidOperationException exception)
        {
            throw new InvalidOperationException("Windows could not save the EAP account. Check the profile's EAP and organization policy. " + exception.Message);
        }
        // Once Windows has accepted EAP data, finish the explicitly requested protected copy even if the page is closing.
        try { await Task.Run(() => vault.Write(adapter, profile.Name, credentials)); }
        catch (Exception exception) when (exception is Win32Exception or ArgumentException)
        {
            throw new InvalidOperationException("Windows accepted the EAP account. Credential Manager could not save the copy used by Show password. Save the account again to retry.");
        }
    }

    private async Task RevealAsync(WifiCard? card, CancellationToken token)
    {
        if (SelectedAdapter is not { } adapter || card is not { HasSavedAccount: true, Profile: { } profile } || !Cards.Contains(card)) return;
        var credentials = await Task.Run(() => vault.Read(adapter.Id, profile.Name), token);
        token.ThrowIfCancellationRequested();
        if (credentials is null)
        {
            await ReadCardsAsync(adapter, token);
            Status = "The saved account is no longer in Windows Credential Manager.";
            return;
        }
        dialogs.Reveal(profile, credentials);
    }

    [RelayCommand]
    private void OpenWindowsWifi()
    {
        try { Process.Start(new ProcessStartInfo("ms-settings:network-wifi") { UseShellExecute = true }); }
        catch (Win32Exception) { Status = "Open Wi-Fi in Windows Settings to set up the network or check policy."; }
    }

    [RelayCommand] private void StopObservation() => _operationCancellation?.Cancel();

    [RelayCommand]
    private void CloseInfo() => Info = null;

    [RelayCommand]
    private Task ShowInfoAsync(WifiCard? card) => RunAsync(async token =>
    {
        if (card is null || !Cards.Any(candidate => ReferenceEquals(card, candidate)) || SelectedAdapter is not { } adapter) return;
        var key = WifiNetworkKey.For(adapter.Id, card);
        var attempts = await history.ReadAsync(key, token);
        var live = await history.CurrentAsync(key, token);
        token.ThrowIfCancellationRequested();
        Info = new WifiInfoViewModel(adapter, card, attempts, live);
        HistoryWarning = history.Warning;
    });

    internal async Task StopAsync()
    {
        dialogs.Close();
        _operationCancellation?.Cancel();
        await _operation;
    }

    private async Task ReadCardsAsync(WifiAdapter? adapter, CancellationToken token)
    {
        if (adapter is null)
        {
            SetCards([]);
            Status = "Windows reported no Wi-Fi adapter.";
            CurrentLink = "—";
            Notice = "";
            SetIp(AdapterIpConfiguration.Empty);
            return;
        }
        var snapshot = await wifi.ReadAsync(adapter.Id, token);
        string? vaultNotice = null;
        var cards = await Task.Run(() =>
        {
            var saved = new HashSet<string>(StringComparer.Ordinal);
            foreach (var profile in snapshot.Profiles.Where(p => p.CanSaveAccount))
            {
                token.ThrowIfCancellationRequested();
                try { if (vault.Contains(adapter.Id, profile.Name)) saved.Add(profile.Name); }
                catch (Win32Exception exception) { vaultNotice = exception.Message; break; }
            }
            return WifiCard.Create(snapshot, saved);
        }, token);
        SetCards(cards);
        CurrentLink = snapshot.ConnectedSsid is { Length: > 0 } name ? "Connected · " + name :
            snapshot.Adapter.State == "Connected" ? "Connected · Windows did not provide SSID details" : snapshot.Adapter.State;
        Notice = string.Join("\n", new[] { snapshot.Notice, vaultNotice }.Where(notice => !string.IsNullOrWhiteSpace(notice)));
        Status = snapshot.AvailabilityKnown ? $"{snapshot.Networks.Select(network => network.SsidHex).Distinct().Count()} networks reported by Windows" :
            "Windows did not provide the Wi-Fi network list.";
        if (!HasAttempt)
        {
            SetIp(snapshot.Adapter.State == "Connected" ? snapshot.Ip : AdapterIpConfiguration.Empty);
            if (Cards.FirstOrDefault(c => c.Connected) is { } connected)
            {
                var key = WifiNetworkKey.For(adapter.Id, connected);
                var live = await history.CurrentAsync(key, token);
                if (live is not null)
                    Info = new WifiInfoViewModel(adapter, connected, await history.ReadAsync(key, token), live, preview: true);
            }
        }
    }

    private async Task ConnectCoreAsync(WifiAdapter adapter, WifiProfile profile, CancellationToken token, bool recheck = false)
    {
        Info = null;
        ResetAttempt();
        HasAttempt = true;
        AttemptTitle = profile.Ssid;
        AttemptResult = "Waiting for Windows…";
        SetIp(AdapterIpConfiguration.Empty);
        foreach (var stage in Enum.GetValues<WifiStage>()) Checkpoints.Add(new(stage));
        var progress = new Progress<WifiCheckpoint>(checkpoint =>
        {
            if (token.IsCancellationRequested || _operationCancellation?.Token != token || Checkpoints.Count <= (int)checkpoint.Stage) return;
            Checkpoints[(int)checkpoint.Stage].Apply(checkpoint);
            if (checkpoint.Address is not { } address) return;
            AttemptResult = $"Connected · {address} · {checkpoint.Evidence}";
            CurrentLink = "Connected · " + profile.Ssid;
            if (Cards.Any(c => c.Profile?.Name == profile.Name && c.Connected)) return;
            Cards = Cards.Select(c => c.Profile?.Name == profile.Name
                ? c with { Connected = true, Address = address.Split(',')[0], Connectable = false, Availability = "Connected" }
                : c.Connected ? c with { Connected = false, Address = "", Availability = "Available" } : c).ToArray();
        });
        var result = await history.ConnectAsync(diagnostics, adapter.Id, profile, progress, token, recheck);
        AttemptResult = result.Summary;
        foreach (var checkpoint in Checkpoints.Where(row => row.Status is "Waiting" or "In progress")) checkpoint.MarkUnobserved();
        SetIp(result.Record?.Outcome == WifiOutcome.Connected ? result.Ip : AdapterIpConfiguration.Empty);
        await ReadCardsAsync(adapter, token);
        var card = Cards.FirstOrDefault(c => c.Profile is { } fresh && WifiNetworkKey.For(adapter.Id, fresh) == WifiNetworkKey.For(adapter.Id, profile));
        if (card is null || result.Record is not { } completed) return;
        var attempts = await history.ReadAsync(completed.Key, token);
        Info = new WifiInfoViewModel(adapter, card, attempts, null, completed);
    }

    private void ResetAttempt()
    {
        HasAttempt = false;
        Checkpoints.Clear();
        AttemptTitle = "Click an available profile to connect.";
        AttemptResult = "";
    }

    private void SetIp(AdapterIpConfiguration ip)
    {
        Addresses = ip.Addresses.Count > 0 ? string.Join(", ", ip.Addresses) : "—";
        Gateways = ip.Gateways.Count > 0 ? string.Join(", ", ip.Gateways) : "—";
        DnsServers = ip.DnsServers.Count > 0 ? string.Join(", ", ip.DnsServers) : "—";
    }

    private Task RunAsync(Func<CancellationToken, Task> operation)
    {
        if (IsBusy) return _operation;
        IsBusy = true;
        _operationCancellation = new();
        return _operation = RunCoreAsync(operation, _operationCancellation);
    }

    private async Task RunCoreAsync(Func<CancellationToken, Task> operation, CancellationTokenSource cancellation)
    {
        // Yield so modal dialog actions always have an assigned operation for shutdown to await.
        await Task.Yield();
        try { await operation(cancellation.Token); }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            Status = "Observation stopped. Windows controls the Wi-Fi connection.";
            if (HasAttempt && Info is null) AttemptResult = Status;
            foreach (var checkpoint in Checkpoints.Where(row => row.Status is "Waiting" or "In progress")) checkpoint.MarkUnobserved();
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or Win32Exception or
            TimeoutException or IOException or PlatformNotSupportedException or NetworkInformationException or System.Text.Json.JsonException)
        {
            Status = exception is ArgumentException or System.Text.Json.JsonException ? "The profile or stored account is invalid." : exception.Message;
            if (HasAttempt && Info is null) AttemptResult = Status;
            foreach (var checkpoint in Checkpoints.Where(row => row.Status is "Waiting" or "In progress")) checkpoint.MarkUnobserved();
        }
        finally
        {
            HistoryWarning = history.Warning;
            _operationCancellation = null;
            cancellation.Dispose();
            IsBusy = false;
        }
    }
}

public sealed partial class WifiProfileChoice(string name, WifiCard? card, bool selected, Action changed) : ObservableObject
{
    public string Name { get; } = name;
    public string Label { get; } = card is null ? $"{name} · Not reported by Windows" :
        card.Ssid == name ? name : $"{card.Ssid} · {name}";
    [ObservableProperty] private bool _isSelected = selected;
    partial void OnIsSelectedChanged(bool value) => changed();
}

public sealed partial class WifiCheckpointRow(WifiStage stage, bool legacy = false) : ObservableObject
{
    public string Title { get; } = stage switch
    {
        WifiStage.Request => "Request", WifiStage.Association => "Association", WifiStage.Authentication => "802.1X / EAP",
        WifiStage.Link => "Secure link", WifiStage.Ip => "IP / DHCP", _ => legacy ? "Gateway" : "Ping · 5 s"
    };
    [ObservableProperty] private string _status = "Waiting";
    [ObservableProperty] private string _elapsed = "—";
    [ObservableProperty] private string _evidence = "";
    [ObservableProperty] private WifiCheckpointState _state = WifiCheckpointState.Pending;

    internal void Apply(WifiCheckpoint checkpoint)
    {
        State = checkpoint.State;
        Status = State switch
        {
            WifiCheckpointState.Passed => "Passed", WifiCheckpointState.Failed => "Failed", WifiCheckpointState.Running => "In progress",
            WifiCheckpointState.Skipped => "Skipped", WifiCheckpointState.Unknown => "Unconfirmed", _ => "Waiting"
        };
        Elapsed = $"+{checkpoint.Elapsed.TotalSeconds:0.00} s";
        Evidence = checkpoint.Evidence;
    }

    internal void MarkUnobserved()
    {
        State = WifiCheckpointState.Unknown;
        Status = "Unconfirmed";
    }
}

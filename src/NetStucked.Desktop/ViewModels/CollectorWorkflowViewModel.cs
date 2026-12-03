using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Core;
using NetStucked.Infrastructure;

namespace NetStucked.Desktop.ViewModels;

public partial class CollectorWorkflowViewModel : ObservableObject
{
    private readonly ConfigCollectorViewModel _owner;
    private readonly CollectorPreflight? _preflight;
    private CancellationTokenSource? _stop;
    private Task? _work;
    private CollectorCredentials? _auth1, _auth2;
    private DateTimeOffset _credentialsExpireAt;
    private CollectorWorkflowReport? _frozenReport;
    private bool _loading;
    private bool _forgetAfterWork;
    private string _source = Path.Combine(Path.GetTempPath(), "manual-collector-input.txt"), _hash = "Manual input";
    private DateTimeOffset _importedAt = DateTimeOffset.UtcNow;
    private Guid _reportId = Guid.NewGuid();
    public ObservableCollection<CollectorInputRowViewModel> Rows { get; } = [];
    public IReadOnlyList<string> Profiles => CollectorProfiles.Names;
    public IReadOnlyList<string> AuthSlots { get; } = ["AUTH1", "AUTH2"];
    public IReadOnlyList<int> PingCounts { get; } = Enumerable.Range(4, 7).ToArray();
    public IReadOnlyList<int> ParallelCounts { get; } = Enumerable.Range(1, 8).ToArray();
    [ObservableProperty] private int _pingCount = 4;
    [ObservableProperty] private bool _ackWarnings;
    [ObservableProperty] private bool _allowNoReplySsh;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private bool _isValidated;
    [ObservableProperty] private int _step;
    [ObservableProperty] private CollectorInputRowViewModel? _selectedInput;
    [ObservableProperty] private string _summary = "Export template, fill Devices, then Import. No connections start automatically.";
    public bool CanEdit => !IsBusy && !_owner.IsRunning;
    private bool DataReady => IsValidated && Rows.Any(r => r.Selected) && Rows.Where(r => r.Selected).All(r => r.Validation is { Errors.Length: 0 } && (r.Validation.Warnings.Length == 0 || AckWarnings));
    public bool CanPing => CanEdit && DataReady;
    private bool SettingsValid => PingCount is >= 4 and <= 10 && _owner.Concurrency is >= 1 and <= 8 && _owner.ConnectTimeout is >= 5 and <= 120 && _owner.CommandTimeout is >= 5 and <= 300 && Path.IsPathFullyQualified(_owner.OutputFolder) && (_owner.WriteTxt || _owner.WriteJson);
    public bool CanAuth => CanPing && SettingsValid && Rows.Any(r => r.Selected && PingPermits(r) && (r.Auth is null || r.Auth.State == "Expired"));
    public bool CanStart => CanEdit && SettingsValid && DataReady && _auth1 is not null && DateTimeOffset.UtcNow < _credentialsExpireAt && _auth1.Username == _owner.Username1
        && (!Rows.Any(r => r.Selected && r.AuthSlot == "AUTH2") || _auth2?.Username == _owner.Username2) && Rows.Where(r => r.Selected).All(Ready);
    public string Detail => SelectedInput?.Detail ?? "Select a source row to inspect its validation and verification results.";
    public string SourceLabel => Path.GetFileName(_source);
    public CollectorWorkflowViewModel(ConfigCollectorViewModel owner, CollectorPreflight? preflight) { _owner = owner; _preflight = preflight; }
    partial void OnPingCountChanged(int value) => Invalidate();
    partial void OnAckWarningsChanged(bool value) => Refresh();
    partial void OnAllowNoReplySshChanged(bool value)
    {
        if (IsBusy) return;
        foreach (var row in Rows.Where(r => r.Selected && r.Ping?.State == "No reply")) { row.PingOverride = value; row.SetAuth(null); }
        _frozenReport = null; Refresh();
    }
    partial void OnSelectedInputChanged(CollectorInputRowViewModel? value) => OnPropertyChanged(nameof(Detail));
    partial void OnIsBusyChanged(bool value) { _owner.NotifyWorkflowState(); Refresh(); }
    public void Refresh()
    {
        OnPropertyChanged(nameof(CanEdit)); OnPropertyChanged(nameof(CanPing)); OnPropertyChanged(nameof(CanAuth)); OnPropertyChanged(nameof(CanStart)); OnPropertyChanged(nameof(Detail));
        VerifyDataCommand.NotifyCanExecuteChanged(); SelectValidCommand.NotifyCanExecuteChanged(); SelectReadyCommand.NotifyCanExecuteChanged(); ResetAuthCommand.NotifyCanExecuteChanged();
    }
    private bool PingPermits(CollectorInputRowViewModel row) => row.Ping?.State is "Pass" or "Partial reply" || row.Ping?.State == "No reply" && row.PingOverride;
    private bool Ready(CollectorInputRowViewModel row) => row.Validation is { Errors.Length: 0 } && (row.Validation.Warnings.Length == 0 || AckWarnings) && PingPermits(row) && row.Auth is { State: "Pass" } a && DateTimeOffset.UtcNow - a.CheckedAt < TimeSpan.FromMinutes(5);
    public void Tick()
    {
        if (IsBusy) return;
        if (_auth1 is not null && DateTimeOffset.UtcNow >= _credentialsExpireAt || Rows.Any(r => r.Auth is { State: "Pass" } a && DateTimeOffset.UtcNow - a.CheckedAt >= TimeSpan.FromMinutes(5)))
        {
            _auth1 = _auth2 = null; _frozenReport = null;
            foreach (var r in Rows.Where(r => r.Auth is { State: "Pass" })) r.SetAuth(r.Auth! with { State = "Expired", Detail = "Auth results expired; enter credentials and verify again." });
            Summary = "Auth results expired after 5 minutes. Enter credentials and Verify Auth again."; Refresh();
        }
    }
    public void Invalidate()
    {
        if (_loading || IsBusy) return;
        _auth1 = _auth2 = null; _frozenReport = null; AllowNoReplySsh = false;
        foreach (var r in Rows) { if (!IsValidated) r.ClearValidation(); r.SetPing(null); r.SetAuth(null); r.PingOverride = false; r.Collection = null; }
        OnPropertyChanged(nameof(AllowNoReplySsh)); Refresh();
    }
    public void CredentialsEdited()
    {
        if (IsBusy) return;
        _auth1 = _auth2 = null; _frozenReport = null;
        foreach (var r in Rows) r.SetAuth(null);
        Refresh();
    }
    public void ForgetCredentials()
    {
        _auth1 = _auth2 = null;
        if (IsBusy) _forgetAfterWork = true; else CredentialsEdited();
    }
    [RelayCommand(CanExecute = nameof(CanEdit))] private void ResetAuth() { CredentialsEdited(); Summary = "Auth reset. Enter credentials and explicitly Verify Auth; rejected credentials are never retried automatically."; }
    public async Task ImportAsync(string path)
    {
        if (!CanEdit) return;
        bool imported = false;
        await WorkAsync(async token =>
        {
            var file = await CollectorWorkbook.ReadAsync(path, token);
            _loading = true;
            try { Rows.Clear(); foreach (var row in file.Rows) Add(row); _source = file.Path; _hash = file.Hash; _importedAt = file.ImportedAt; }
            finally { _loading = false; }
            IsValidated = false; _reportId = Guid.NewGuid(); _auth1 = _auth2 = null; _frozenReport = null; AckWarnings = false; Step = 0;
            imported = true;
        });
        if (imported && Rows.Count > 0 && !IsBusy) VerifyData();
    }
    public void LoadManual()
    {
        if (!CanEdit) return;
        try
        {
            // Parse lines independently so duplicate endpoints remain reviewable source rows.
            var targets = _owner.TargetText.Split('\n').Select((line, i) => (Line: line.Trim(), Number: i + 1))
                .Where(v => v.Line.Length > 0 && !v.Line.StartsWith('#')).Select(v => CollectorInputParser.Parse(v.Line, 22).Single() with { Line = v.Number }).ToArray();
            _loading = true; Rows.Clear();
            foreach (var t in targets) Add(new(t.Line, "", t.Host, CollectorProfiles.Display(t.DeviceProfile.Length > 0 ? t.DeviceProfile : _owner.Profile), t.Port.ToString(), "AUTH" + (t.AuthSlot ?? 1), t.Description));
            _source = Path.Combine(Path.GetTempPath(), "manual-collector-input.txt"); _hash = "Manual input"; _importedAt = DateTimeOffset.UtcNow;
        }
        catch (ArgumentException ex) { Summary = ex.Message; }
        finally { _loading = false; IsValidated = false; Invalidate(); }
        if (Rows.Count > 0) VerifyData();
    }
    private void Add(CollectorInput input)
    {
        var row = new CollectorInputRowViewModel(input);
        row.PropertyChanged += (_, e) =>
        {
            if (_loading || IsBusy) return;
            if (e.PropertyName is nameof(row.Label) or nameof(row.Address) or nameof(row.Profile) or nameof(row.Port) or nameof(row.AuthSlot) or nameof(row.Description)) { IsValidated = false; Invalidate(); }
            else if (e.PropertyName == nameof(row.Selected)) { _frozenReport = null; Refresh(); }
        };
        Rows.Add(row);
    }
    [RelayCommand(CanExecute = nameof(CanEdit))] private void VerifyData()
    {
        try
        {
            Invalidate(); var validations = CollectorInputValidation.Validate(Rows.Select(r => r.Input));
            foreach (var validation in validations) Rows.Single(r => r.SourceRow == validation.Input.SourceRow).SetValidation(validation);
            IsValidated = true; Summary = $"{Rows.Count} rows · Ready {validations.Count(v => v.State == "Ready")} · Warning {validations.Count(v => v.State == "Warning")} · Error {validations.Count(v => v.State == "Error")}. Select or fix rows explicitly.";
        }
        catch (ArgumentException ex) { IsValidated = false; Summary = ex.Message; }
        Refresh();
    }
    [RelayCommand(CanExecute = nameof(CanEdit))] private void SelectValid()
    { if (!IsValidated) { Summary = "Verify Data first."; return; } foreach (var r in Rows) r.Selected = r.Validation?.Errors.Length == 0; Refresh(); }
    [RelayCommand(CanExecute = nameof(CanEdit))] private void SelectReady()
    { foreach (var r in Rows) r.Selected = r.Selected && Ready(r); Refresh(); }
    public async Task VerifyPingAsync()
    {
        if (!CanPing || _preflight is null) { Summary = "Verify Data, select valid rows and acknowledge warnings first."; return; }
        Invalidate(); var rows = Rows.Where(r => r.Selected).Select(r => r.Input).ToArray(); int count = PingCount, parallel = _owner.Concurrency;
        await WorkAsync(token => _preflight.PingAsync(rows, count, parallel, p => System.Windows.Application.Current.Dispatcher.Invoke(() => { Rows.Single(r => r.SourceRow == p.SourceRow).SetPing(p); Refresh(); }), token));
        Summary = $"Ping finished · {count} attempts/device · Parallel {parallel}. No reply does not prove the device is down.";
    }
    public async Task VerifyAuthAsync(string password1, string enable1, string password2, string enable2)
    {
        if (!CanAuth || _preflight is null) { Summary = "Verify Ping first, allow SSH explicitly for No reply, or reset Auth for a new attempt."; return; }
        try
        {
            var a = password1.Length == 0 && _auth1 is not null ? _auth1 : new CollectorCredentials(_owner.Username1, password1, enable1);
            var b = _owner.UseAuth2 ? password2.Length == 0 && _auth2 is not null ? _auth2 : new CollectorCredentials(_owner.Username2, password2, enable2) : null;
            var inputs = Rows.Where(r => r.Selected && PingPermits(r) && (r.Auth is null || r.Auth.State == "Expired")).Select(r => r.Input).ToArray();
            var options = Options();
            _ = new CollectorRun(options, inputs.Select(r => r.Target), [CollectorCommands.Basic(options.DeviceProfile)], CollectorCommands.Lines(CollectorCommands.Collection(options.DeviceProfile)), new Dictionary<string, string>(), a, b);
            // Changing credentials requires explicit reset; each selected slot receives at most one attempt.
            _auth1 = a; _auth2 = b; _credentialsExpireAt = DateTimeOffset.UtcNow.AddMinutes(5); _frozenReport = null;
            await WorkAsync(token => _preflight.AuthAsync(inputs, options, a, b, p => System.Windows.Application.Current.Dispatcher.Invoke(() => { Rows.Single(r => r.SourceRow == p.SourceRow).SetAuth(p); Refresh(); }), token));
            Summary = "Auth verification finished; no collection commands were sent. Login success is not command permission. Select Ready rows, then Start.";
        }
        catch (ArgumentException ex) { _auth1 = _auth2 = null; Summary = ex.Message; }
        Refresh();
    }
    private CollectorOptions Options() => new(CollectorProtocol.Ssh, "Cisco IOS-XE", _owner.OutputFolder, _owner.Concurrency, _owner.ConnectTimeout, _owner.CommandTimeout, _owner.WriteTxt, _owner.WriteJson);
    public async Task StartAsync()
    {
        if (!CanStart || _auth1 is null) { Summary = "Start blocked: select valid rows, complete Ping policy and Verify Auth. Expired/edited credentials require re-verification."; return; }
        var selected = Rows.Where(r => r.Selected).ToArray(); var options = Options();
        var run = new CollectorRun(options, selected.Select(r => r.Input.Target), [CollectorCommands.Basic(options.DeviceProfile)], CollectorCommands.Lines(CollectorCommands.Collection(options.DeviceProfile)), new Dictionary<string, string>(), _auth1, _auth2);
        var before = BuildReport() with { Id = run.Id }; _auth1 = _auth2 = null; Step = 3;
        await WorkAsync(async _ =>
        {
            await _owner.ExecuteRunAsync(run);
            foreach (var r in Rows) r.Collection = _owner.Results.FirstOrDefault(v => v.Result.Target.Line == r.SourceRow)?.Result;
            _frozenReport = before with { Rows = before.Rows.Select(r => r with { Collection = Rows.Single(v => v.SourceRow == r.Validation.Input.SourceRow).Collection }).ToImmutableArray() };
        });
        Summary = _owner.Message; Refresh();
    }
    private async Task WorkAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy) return;
        _stop = new(); IsBusy = true;
        try { _work = action(_stop.Token); await _work; }
        catch (OperationCanceledException) { Summary = "Cancelled; completed observations retained, unattempted rows remain Not checked."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { Summary = ex.Message; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Summary = "Operation could not complete. Check the workbook/runtime and settings; no credentials or device exception contents were logged."; }
        finally
        {
            _work = null; _stop.Dispose(); _stop = null;
            if (_forgetAfterWork)
            {
                _auth1 = _auth2 = null; _forgetAfterWork = false;
                foreach (var row in Rows.Where(r => r.Auth is { State: "Pass" })) row.SetAuth(row.Auth! with { State = "Expired", Detail = "Waiting credentials were discarded on navigation; enter credentials and verify again." });
            }
            IsBusy = false;
        }
    }
    public async Task StopAsync() { _auth1 = _auth2 = null; if (_stop is not null) { await _stop.CancelAsync(); if (_work is { } work) { try { await work; } catch (OperationCanceledException) { } } } }
    public Task TemplateAsync(string path) => WorkAsync(token => CollectorWorkbook.TemplateAsync(path, token));
    public Task ReportAsync(string path)
    {
        if (!IsValidated) { Summary = "Verify Data before exporting a report."; return Task.CompletedTask; }
        var report = _frozenReport ?? BuildReport(); return WorkAsync(token => CollectorWorkbook.ReportAsync(path, report with { ExportedAt = DateTimeOffset.UtcNow }, token));
    }
    public CollectorWorkflowReport BuildReport() => new(_reportId, _source, _hash, _importedAt, PingCount, _owner.Concurrency, DateTimeOffset.UtcNow,
        Rows.Select(r => new CollectorReportRow(r.Validation ?? new(r.Input, ["Pending Data verification"], []), r.Selected, r.PingOverride, r.Ping, r.Auth, r.Collection,
            !r.Selected ? r.Validation?.Errors.Length > 0 ? "Data error; explicitly not selected." : r.Auth?.State == "Rejected" ? "Auth rejected; explicitly not selected." : "Explicitly not selected." : "")).ToImmutableArray());
}

public partial class CollectorInputRowViewModel : ObservableObject
{
    public int SourceRow { get; }
    [ObservableProperty] private bool _selected = true;
    [ObservableProperty] private string _label;
    [ObservableProperty] private string _address;
    [ObservableProperty] private string _profile;
    [ObservableProperty] private string _port;
    [ObservableProperty] private string _authSlot;
    [ObservableProperty] private string _description;
    public CollectorInputRowViewModel(CollectorInput input) { SourceRow = input.SourceRow; _label = input.Label; _address = input.Address; _profile = CollectorProfiles.Display(input.Profile) is { Length: > 0 } p ? p : input.Profile; _port = input.Port; _authSlot = input.AuthSlot; _description = input.Description; }
    public CollectorInput Input => new(SourceRow, Label ?? "", Address ?? "", Profile ?? "", Port ?? "", AuthSlot ?? "", Description ?? "");
    public CollectorValidation? Validation { get; private set; }
    public CollectorPingObservation? Ping { get; private set; }
    public CollectorAuthObservation? Auth { get; private set; }
    public bool PingOverride { get; set; }
    private CollectorResult? _collection;
    public CollectorResult? Collection { get => _collection; set { _collection = value; OnPropertyChanged(); OnPropertyChanged(nameof(CollectionState)); OnPropertyChanged(nameof(CollectionDetail)); } }
    public string DataState => Validation?.State ?? "Pending";
    public string PingState => Ping?.State ?? "Not checked";
    public string PingStats => Ping is { } p ? $"{p.Received}/{p.Sent} reply · Loss {p.Loss:0.#}% · Avg {p.Average:0.###} ms" : "—";
    public string RttStats => Ping is { Received: > 0 } p ? $"{p.Min:0.###} / {p.Average:0.###} / {p.Max:0.###} ms" : "—";
    public string AuthState => Auth?.State ?? "Not checked";
    public string Trust => Auth?.Trust ?? "Not established";
    public string ValidationDetail => string.Join("; ", (Validation?.Errors ?? []).Concat(Validation?.Warnings ?? []));
    public string CollectionState => Collection?.State.ToString() ?? (Selected ? "Not started" : "Skipped");
    public string CollectionDetail => Collection?.Detail ?? (Selected ? "" : Validation?.Errors.Length > 0 ? "Data error; explicitly not selected." : "Explicitly not selected.");
    partial void OnSelectedChanged(bool value) { OnPropertyChanged(nameof(CollectionState)); OnPropertyChanged(nameof(CollectionDetail)); }
    public string Detail => string.Join('\n', (Validation?.Errors ?? []).Concat(Validation?.Warnings ?? []).Concat(Auth is { } a ? [a.Detail] : []));
    public void SetValidation(CollectorValidation v) { Validation = v; Changed(); }
    public void ClearValidation() { Validation = null; Changed(); }
    public void SetPing(CollectorPingObservation? p) { Ping = p; Changed(); }
    public void SetAuth(CollectorAuthObservation? a) { Auth = a; Changed(); }
    private void Changed() { OnPropertyChanged(nameof(DataState)); OnPropertyChanged(nameof(PingState)); OnPropertyChanged(nameof(PingStats)); OnPropertyChanged(nameof(RttStats)); OnPropertyChanged(nameof(AuthState)); OnPropertyChanged(nameof(Trust)); OnPropertyChanged(nameof(Detail)); OnPropertyChanged(nameof(ValidationDetail)); OnPropertyChanged(nameof(CollectionDetail)); }
}

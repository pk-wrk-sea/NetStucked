using System.Collections.ObjectModel;
using System.Net;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Core;
using NetStucked.Infrastructure;
using NetStucked.Desktop.Services;

namespace NetStucked.Desktop.ViewModels;

public sealed partial class TraceQueueRow(int number, TargetDefinition target) : ObservableObject
{
    public int Number { get; } = number;
    public string Host => target.Host;
    public string Description => target.Description;
    [ObservableProperty] private string _status = "Queued";
    public IReadOnlyList<TraceHopSnapshot> Hops { get; internal set; } = [];
}

public sealed partial class TraceQueueViewModel(IIcmpProbe probe, IDnsResolver dns, ITcpProbe? tcp, UserSettingsStore store, IDesktopDialogs dialogs, Func<bool> manualActive) : ObservableObject
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private CancellationTokenSource? _cancel;
    public ObservableCollection<TraceQueueRow> Rows { get; } = [];
    public int[] ParallelChoices { get; } = [1, 2, 3, 4, 5];
    [ObservableProperty] private string _targetText = "";
    [ObservableProperty] private string _message = "Up to 4,096 IPv4 destinations; one trace per destination. Continuous tracing stays in Sessions.";
    [ObservableProperty] private int _parallel = 2;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private TraceQueueRow? _selectedRow;
    public bool CanEdit => !IsRunning;
    public int Pending => Rows.Count(r => r.Status == "Queued");
    public int Active => Rows.Count(r => r.Status == "Tracing");
    public IReadOnlyList<TraceHopSnapshot> SelectedHops => SelectedRow?.Hops ?? [];
    public event Action? RunningChanged;
    partial void OnSelectedRowChanged(TraceQueueRow? value) => OnPropertyChanged(nameof(SelectedHops));
    partial void OnIsRunningChanged(bool value) { OnPropertyChanged(nameof(CanEdit)); StartCommand.NotifyCanExecuteChanged(); StopCommand.NotifyCanExecuteChanged(); RunningChanged?.Invoke(); }
    private bool CanStart() => !IsRunning;
    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync()
    {
        if (IsRunning) return;
        if (manualActive()) { dialogs.ShowError("Stop or close the manual trace sessions before starting the queue."); return; }
        IReadOnlyList<TargetDefinition> targets;
        try { targets = TraceQueue.Parse(TargetText); if (!ParallelChoices.Contains(Parallel)) throw new ArgumentException("Choose 1–5 workers."); }
        catch (ArgumentException ex) { Message = ex.Message; dialogs.ShowError(ex.Message); return; }
        if (targets.Count > 256 && !dialogs.Confirm("Traceroute scope", $"Trace {targets.Count:N0} destinations once with {Parallel} workers? Each destination can send probes across up to {store.Preferences.Trace.MaxHops} hops.")) return;
        var settings = store.Preferences.Trace with { Continuous = false };
        settings.Validate();
        Rows.Clear(); SelectedRow = null;
        foreach (var target in targets) Rows.Add(new(Rows.Count + 1, target));
        var jobs = Rows.ToArray(); int completed = 0;
        _cancel = new(); IsRunning = true;
        try
        {
            await TraceQueue.RunAsync(jobs, Parallel, async (row, token) =>
            {
                await _dispatcher.InvokeAsync(() => { row.Status = "Tracing"; Message = $"Tracing · {completed:N0} / {jobs.Length:N0} completed"; });
                await using var engine = new TracerouteMonitoringService(probe, dns, tcp);
                try
                {
                    await engine.StartAsync(row.Host, settings).ConfigureAwait(false);
                    while (engine.State is SessionState.Running or SessionState.Starting) await Task.Delay(50, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    var hops = engine.Snapshot();
                    string status = engine.State == SessionState.Error ? "Error: " + engine.LastError : engine.Outcome;
                    await _dispatcher.InvokeAsync(() => { row.Hops = hops; row.Status = status; completed++; SelectedRow ??= row; OnPropertyChanged(nameof(SelectedHops)); Message = $"Tracing · {completed:N0} / {jobs.Length:N0} completed"; });
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    await engine.StopAsync().ConfigureAwait(false);
                    var hops = engine.Snapshot();
                    await _dispatcher.InvokeAsync(() => { row.Hops = hops; row.Status = "Cancelled"; });
                    throw;
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                {
                    await _dispatcher.InvokeAsync(() => { row.Status = "Error: " + ex.Message; completed++; });
                }
            }, _cancel.Token);
            Message = $"Completed · {completed:N0} destinations";
        }
        catch (OperationCanceledException) { Message = $"Stopped · {completed:N0} completed; partial hop evidence retained"; }
        finally
        {
            foreach (var row in Rows.Where(r => r.Status == "Queued")) row.Status = "Not started";
            _cancel.Dispose(); _cancel = null; IsRunning = false;
            OnPropertyChanged(nameof(SelectedHops));
        }
    }
    private bool CanStop() => IsRunning;
    [RelayCommand(CanExecute = nameof(CanStop))] private Task StopAsync() => StopForUpdateAsync();
    public async Task StopForUpdateAsync()
    {
        if (_cancel is { } cancel) await cancel.CancelAsync();
        if (StartCommand.ExecutionTask is { } task) await task;
    }
    [RelayCommand] private async Task LoadAsync() { if (CanEdit && await dialogs.LoadTargetsAsync() is { } text) TargetText = text; }
    [RelayCommand] private Task SaveAsync() => dialogs.SaveTargetsAsync(TargetText);
    [RelayCommand] private Task ExportAsync()
    {
        string csv = "Destination,Description,Outcome,Hop,Address,Status,Sent,Received,LossPercent,LastMs\n";
        csv += string.Join('\n', Rows.SelectMany(row => row.Hops.Count == 0
            ? new[] { string.Join(',', new[] { row.Host, row.Description, row.Status, "", "", "", "", "", "", "" }.Select(CsvExporter.Cell)) }
            : row.Hops.Select(h => string.Join(',', new object?[] { row.Host, row.Description, row.Status, h.Hop, h.Address, h.Status, h.Sent, h.Received, h.LossPercent, h.Last }.Select(CsvExporter.Cell)))));
        return dialogs.ExportAsync("NetStucked-trace-queue.csv", csv);
    }
}

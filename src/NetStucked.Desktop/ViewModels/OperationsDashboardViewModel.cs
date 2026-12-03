using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Core;

namespace NetStucked.Desktop.ViewModels;

public sealed partial class DiagnosticJobRow(string tool) : ObservableObject
{
    public string Tool { get; } = tool;
    [ObservableProperty] private string _scope = "—";
    [ObservableProperty] private string _status = "Idle";
}
public sealed record DiagnosticAttention(string Tool, string Target, string Observation);

public sealed partial class OperationsDashboardViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private long _lastRefresh;
    public ObservableCollection<DiagnosticJobRow> Jobs { get; } = [new("Live Ping"), new("Traceroute"), new("Port Test"), new("DNS Resolver"), new("MAC Checker")];
    public ObservableCollection<DiagnosticAttention> Attention { get; } = [];
    [ObservableProperty] private int _runningJobs;
    [ObservableProperty] private int _queuedTargets;
    [ObservableProperty] private string _updated = "No probes started";
    public OperationsDashboardViewModel(MainViewModel owner) => _owner = owner;
    [RelayCommand] private void Open(string? page) { if (page is not null) _owner.NavigateCommand.Execute(page); }
    public void Refresh(bool force = false)
    {
        long now = Environment.TickCount64;
        if (!force && now - _lastRefresh < 1000) return;
        _lastRefresh = now;
        var ping = _owner.Ping.DiagnosticsSnapshot();
        var port = _owner.Port.DiagnosticsSnapshot();
        Jobs[0].Scope = $"{ping.Count:N0} targets"; Jobs[0].Status = _owner.Ping.State.ToString();
        Jobs[1].Scope = $"{_owner.TraceWorkspace.Sessions.Count(s => s.IsActive)} sessions · {_owner.TraceWorkspace.Queue.Active} queue workers";
        Jobs[1].Status = _owner.TraceWorkspace.Queue.IsRunning ? _owner.TraceWorkspace.Queue.Message : _owner.TraceWorkspace.IsActive ? "Running" : "Idle";
        Jobs[2].Scope = $"{port.Count:N0} endpoints"; Jobs[2].Status = _owner.Port.State.ToString();
        Jobs[3].Scope = $"{_owner.Dns.Results.Count:N0} results"; Jobs[3].Status = _owner.Dns.Message;
        Jobs[4].Scope = $"{_owner.Mac.Results.Count:N0} results"; Jobs[4].Status = _owner.Mac.Message;
        RunningJobs = new[] { _owner.Ping.IsActive, _owner.TraceWorkspace.IsActive, _owner.Port.IsActive, _owner.Dns.IsRunning, _owner.Mac.IsRunning }.Count(active => active);
        QueuedTargets = _owner.TraceWorkspace.Queue.Pending;
        var attention = ping.Where(r => r.Sent > 0 && r.Status is "Unreachable" or "Warn")
            .Take(100).Select(r => new DiagnosticAttention("Live Ping", r.Host, r.Status == "Unreachable" ? "No ICMP reply" : "RTT / loss threshold"))
            .Concat(port.Where(r => r.Attempts > 0 && r.Status is "Timeout" or "Refused" or "Error").Take(100).Select(r => new DiagnosticAttention("Port Test", r.Host, r.Status)))
            .Take(100).ToArray();
        if (!Attention.SequenceEqual(attention)) { Attention.Clear(); foreach (var row in attention) Attention.Add(row); }
        Updated = $"Observed this session · {DateTime.Now:HH:mm:ss} · up to 100 attention rows";
    }
}

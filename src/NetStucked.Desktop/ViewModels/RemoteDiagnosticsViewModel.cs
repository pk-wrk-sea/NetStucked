using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetStucked.Core;
using NetStucked.Desktop.Services;
using NetStucked.Infrastructure;

namespace NetStucked.Desktop.ViewModels;

public sealed record RemotePingRow(string Address, int Received = 0, int Sent = 0, double? Last = null,
    double Sum = 0, int Samples = 0, double? Max = null)
{
    public string Loss => Sent == 0 ? "—" : $"{100d * (Sent - Received) / Sent:F1}%";
    public double? Average => Samples == 0 ? null : Sum / Samples;
    public string Status { get; init; } = "Ready";
    public RemotePingRow Add(bool reply, double? rtt) => new(Address, Received + (reply ? 1 : 0), Sent + 1, rtt, Sum + (rtt ?? 0),
        Samples + (rtt.HasValue ? 1 : 0), rtt.HasValue ? Math.Max(Max ?? 0, rtt.Value) : Max)
    { Status = reply ? "Reply" : "No reply" };
}

public sealed partial class RemoteDevice(RemoteProfile profile) : ObservableObject
{
    public RemoteProfile Profile { get; internal set; } = profile;
    public string Name => Profile.Name;
    public override string ToString() => Name;
    public string Source => $"{Profile.Platform}  ·  Source {(Profile.Source == "" ? "Auto" : Profile.Source)}  ·  VRF {(Profile.Vrf == "" ? "default" : Profile.Vrf)}";
    public string Trust => Profile.Fingerprint == "" ? "Verify key" : "Pinned";
    [ObservableProperty] private string _state = "Disconnected";
    [ObservableProperty] private string _tasks = "—";
    [ObservableProperty] private string _uptime = "—";
    [ObservableProperty] private int _open;
    [ObservableProperty] private string _targets = "";
    [ObservableProperty] private string _destination = "";
    [ObservableProperty] private int _pingInterval = 1;
    [ObservableProperty] private int _traceInterval = 5;
    [ObservableProperty] private string _pingStatus = "Ready";
    [ObservableProperty] private string _traceStatus = "Ready";
    [ObservableProperty] private string _raw = "";
    [ObservableProperty] private string _path = "";
    [ObservableProperty] private bool _pingFree = true;
    [ObservableProperty] private bool _traceFree = true;
    [ObservableProperty] private RemoteHop? _selectedHop;
    public ObservableCollection<RemoteHop> Hops { get; } = [];
    public ObservableCollection<RemotePingRow> Pings { get; } = [];
    public ObservableCollection<string> Timeline { get; } = [];
    public ObservableCollection<string> Comparison { get; } = [];
    public void Pinned() => OnPropertyChanged(nameof(Trust));
    internal void Event(string text)
    {
        Timeline.Insert(0, $"{DateTime.Now:HH:mm:ss}   {text}");
        if (Timeline.Count > 120) Timeline.RemoveAt(120);
    }
}

public sealed partial class RemoteJob(RemoteDevice device, string task, int number) : ObservableObject
{
    public string Id { get; } = $"SSH-{number:00}";
    public RemoteDevice Device { get; } = device;
    [ObservableProperty] private string _kind = task;
    [ObservableProperty] private string _state = "Connecting";
    [ObservableProperty] private string _duration = "—";
    [ObservableProperty] private string _target = "—";
    internal DateTimeOffset? Opened;
    internal readonly CancellationTokenSource Cancel = new();
    internal Task Completion = Task.CompletedTask;
    internal bool Paused;
    internal long Next;
    internal readonly RemoteRoute Route = new();
    internal RemoteHop[]? Baseline;
    internal string? LastError;
}

public sealed partial class RemoteDiagnosticsViewModel : ObservableObject
{
    private readonly RemoteProfileStore _store;
    private readonly IRemoteTransport _transport;
    private readonly ISecretVault _vault;
    private readonly IDesktopDialogs _dialogs;
    private int _sequence;
    private bool _stopping, _invalidStore;
    public bool HasJobs => Sessions.Count > 0;
    public ObservableCollection<RemoteDevice> Devices { get; } = [];
    public ObservableCollection<RemoteJob> Sessions { get; } = [];
    public ObservableCollection<string> SessionLog { get; } = [];
    public int[] Intervals { get; } = [1, 2, 5, 10, 15, 30, 60];
    [ObservableProperty] private RemoteDevice? _selected;
    [ObservableProperty] private int _tab;
    [ObservableProperty] private int _details;
    [ObservableProperty] private int _managerTab;
    [ObservableProperty] private string _summary = "0 SSH sessions";
    [ObservableProperty] private string _message = "Add a Cisco device or choose a saved profile. Connections start only on request.";
    public RemoteDiagnosticsViewModel(RemoteProfileStore store, IRemoteTransport transport, ISecretVault vault, IDesktopDialogs dialogs)
    {
        _store = store; _transport = transport; _vault = vault; _dialogs = dialogs;
        try
        {
            foreach (var profile in store.Read()) Devices.Add(new(profile));
            Selected = Devices.FirstOrDefault();
        }
        catch { _invalidStore = true; Message = "Unable to load remote-devices.json. Existing profiles have not been overwritten."; }
    }

    private void SaveProfiles() => _store.Write(Devices.Select(d => d.Profile));
    [RelayCommand]
    private void Edit(string action)
    {
        if (_invalidStore) return;
        var old = action == "Add" ? null : Selected;
        if (old == null && action != "Add") return;
        if (old == null && Devices.Count >= 100) { Message = "Profile limit reached (100)."; return; }
        if (Sessions.Any(j => j.Device == old)) { Message = "Disconnect this device before changing its profile."; return; }
        var dialog = new Views.RemoteProfileDialog(old?.Profile);
        if (dialog.ShowDialog() != true || dialog.Profile is not { } next) return;
        if (Devices.Any(v => v != old && (v.Name.Equals(next.Name, StringComparison.OrdinalIgnoreCase) ||
            v.Profile.Address == next.Address && v.Profile.Port == next.Port)))
        { dialog.ClearPassword(); Message = "Name or SSH endpoint already exists."; return; }
        try
        {
            var list = Devices.Select(d => d.Profile).ToList();
            if (old != null) list[Devices.IndexOf(old)] = next; else list.Add(next);
            bool updated = dialog.Password.Length > 0;
            if (updated) _vault.Write(RemoteProfileStore.Secret(next), dialog.Password);
            try { _store.Write(list); }
            catch { if (updated) _vault.Delete(RemoteProfileStore.Secret(next)); throw; }
            var replacement = new RemoteDevice(next);
            if (old != null) Devices[Devices.IndexOf(old)] = replacement; else Devices.Add(replacement);
            Selected = replacement;
            Message = "Profile saved. Use Test SSH to check access and verify the host key.";
            if (updated && old != null) _vault.Delete(RemoteProfileStore.Secret(old.Profile));
        }
        catch { Message = "Windows could not finish saving this profile or updating Credential Manager. Check the selected profile."; }
        finally { dialog.ClearPassword(); }
    }

    [RelayCommand]
    private void Remove()
    {
        if (Selected is not { } device || _invalidStore) return;
        if (Sessions.Any(j => j.Device == device)) { Message = "Disconnect before removing this profile."; return; }
        if (!_dialogs.ConfirmRemote("Remove device", $"Remove {device.Name} and its saved SSH credential?")) return;
        try
        {
            _store.Write(Devices.Where(v => v != device).Select(v => v.Profile));
            Devices.Remove(device); Selected = Devices.FirstOrDefault();
            _vault.Delete(RemoteProfileStore.Secret(device.Profile)); Message = "Device removed.";
        }
        catch { Message = "Profile or Windows credential could not be removed. Check Credential Manager."; }
    }

    [RelayCommand]
    private void Open(string mode)
    {
        if (Selected != null) Tab = mode == "Ping" ? 1 : 2;
    }
    [RelayCommand]
    private void Follow(RemotePingRow row)
    {
        if (Selected is not { } v || row == null) return;
        if (!v.TraceFree && v.Destination != row.Address) { Message = "Stop the active trace on this device before changing its destination."; return; }
        v.Destination = row.Address; Tab = 2; Details = 0;
    }
    [RelayCommand]
    private void ShowHistory(RemoteHop hop)
    {
        if (Selected != null && hop != null) { Selected.SelectedHop = hop; Details = 0; }
    }
    [RelayCommand]
    private void Start(string kind)
    {
        if (_stopping || Selected is not { } device) return;
        var owned = Sessions.Where(j => j.Device == device).ToArray();
        var prior = owned.FirstOrDefault(j => j.Kind == kind);
        if (prior != null) { if (prior.Paused) Toggle(prior); else Message = "This task already has a session."; return; }
        if (owned.Any(j => j.State is "Connecting" or "Closing" || j.Kind == "Test") ||
            (kind is "Idle" or "Test" && owned.Length > 0))
        { Message = "This device already has an open or pending session."; return; }
        var idle = owned.FirstOrDefault(j => j.Kind == "Idle");
        if (idle == null && Sessions.Count >= 8) { Message = "Up to eight simultaneous SSH sessions."; return; }
        if (kind == "Ping")
        {
            var ips = device.Targets.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
            if (ips.Length is < 1 or > 4 || !ips.All(RemoteCli.IsHost)) { Message = "Enter one to four IPv4 addresses separated by commas."; return; }
            device.Pings.Clear(); foreach (var ip in ips) device.Pings.Add(new(ip));
        }
        if (kind == "Trace")
        {
            device.Destination = device.Destination.Trim();
            if (!RemoteCli.IsHost(device.Destination)) { Message = "Enter one destination IPv4 address."; return; }
            device.SelectedHop = null; device.Hops.Clear(); device.Timeline.Clear(); device.Comparison.Clear();
            device.Raw = device.Path = ""; Details = 0;
        }
        var job = idle ?? new RemoteJob(device, kind, ++_sequence);
        job.Kind = kind;
        job.Target = kind switch { "Ping" => string.Join(", ", device.Pings.Select(p => p.Address)), "Trace" => device.Destination, _ => "—" };
        job.Next = 0;
        if (idle == null) { Sessions.Add(job); job.Completion = RunAsync(job); }
        else { job.State = "Running"; Log(job, "Reused idle SSH"); }
        Tick();
    }

    private void Log(RemoteJob job, string text)
    {
        Message = $"{job.Id} · {job.Device.Name} · {job.Kind} · {text}";
        SessionLog.Insert(0, $"{DateTime.Now:HH:mm:ss}   {Message}");
        if (SessionLog.Count > 160) SessionLog.RemoveAt(160);
        if (job.Kind == "Trace") job.Device.Event(text);
    }
    public void Tick()
    {
        int open = 0;
        foreach (var j in Sessions)
        {
            if (j.Opened is not { } start) continue;
            open++; j.Duration = (DateTimeOffset.UtcNow - start).ToString(@"hh\:mm\:ss");
        }
        var count = Sessions.Select(j => j.Device).Distinct().Count();
        Summary = $"{open} SSH open · {Sessions.Count(j => j.Paused)} paused · {count} device{(count == 1 ? "" : "s")}";
        foreach (var v in Devices)
        {
            var jobs = Sessions.Where(j => j.Device == v).ToArray();
            v.Open = jobs.Count(j => j.Opened != null);
            v.Tasks = jobs.Length == 0 ? "—" : string.Join(" + ", jobs.Select(j => j.Kind + (j.Paused ? " Ⅱ" : "")));
            v.Uptime = jobs.FirstOrDefault(j => j.Opened != null)?.Duration ?? "—";
            if (jobs.Length > 0) v.State = v.Open > 0 ? "Connected" : jobs[0].State;
            v.PingFree = jobs.All(j => j.Kind != "Ping"); v.TraceFree = jobs.All(j => j.Kind != "Trace");
            foreach (var j in jobs)
            {
                string state = $"{j.Id} · {j.State} · {j.Duration}";
                if (j.Kind == "Trace") v.TraceStatus = state;
                if (j.Kind == "Ping") v.PingStatus = state;
            }
        }
    }
    [RelayCommand]
    private void Toggle(RemoteJob? job)
    {
        if (job?.Opened == null || job.Kind is "Test" or "Idle" || job.Cancel.IsCancellationRequested) return;
        job.Paused = !job.Paused; job.State = job.Paused ? "Paused" : "Running";
        Log(job, job.Paused ? "Paused · SSH remains open" : "Resumed"); Tick();
    }
    [RelayCommand] private void Pause(string mode) => Toggle(Sessions.FirstOrDefault(j => j.Device == Selected && j.Kind == mode));
    [RelayCommand] private Task Stop(string mode) => End(Sessions.Where(j => j.Device == Selected && j.Kind == mode));
    [RelayCommand] private Task CloseJob(RemoteJob job) => End([job]);
    [RelayCommand]
    private Task Disconnect(string scope)
    {
        var list = Sessions.Where(j => scope == "All" || j.Device == Selected).ToArray();
        return list.Length > 0 && _dialogs.ConfirmRemote("Disconnect SSH", $"Stop {list.Length} remote session(s) and retain the last results?")
            ? End(list) : Task.CompletedTask;
    }
    private static Task End(IEnumerable<RemoteJob> jobs)
    {
        var snapshot = jobs.ToArray();
        foreach (var j in snapshot) { j.State = "Closing"; j.Cancel.Cancel(); }
        return Task.WhenAll(snapshot.Select(j => j.Completion));
    }
    public async Task StopAsync(bool shutdown = false)
    {
        _stopping = true;
        try { await End(Sessions); }
        finally { _stopping = shutdown; }
    }

    private async Task RunAsync(RemoteJob j)
    {
        await Task.Yield();
        var token = j.Cancel.Token;
        var v = j.Device;
        try
        {
            Log(j, "Connecting");
            IRemoteShell shell;
            try { shell = await _transport.ConnectAsync(v.Profile, token); }
            catch (UnknownRemoteKey key)
            {
                token.ThrowIfCancellationRequested();
                if (!_dialogs.ConfirmRemote("Verify SSH host key", $"{v.Name}   {v.Profile.Address}:{v.Profile.Port}\n\n{key.Fingerprint}\n\nCompare with a trusted fingerprint from your administrator. Save this key and authenticate only if it matches.")) return;
                token.ThrowIfCancellationRequested();
                var original = v.Profile; v.Profile = original with { Fingerprint = key.Fingerprint };
                try { SaveProfiles(); v.Pinned(); } catch { v.Profile = original; throw; }
                shell = await _transport.ConnectAsync(v.Profile, token);
            }
            await using var owned = shell;
            token.ThrowIfCancellationRequested();
            j.Opened = DateTimeOffset.UtcNow;
            j.State = j.Kind == "Idle" ? "Idle" : "Running"; Log(j, "SSH connected · host key verified"); Tick();
            if (j.Kind == "Test") { Log(j, "SSH test passed · closing test session"); return; }
            while (!token.IsCancellationRequested)
            {
                if (!shell.Connected) throw new IOException();
                if (j.Paused || j.Kind == "Idle" || Environment.TickCount64 < j.Next) { await Task.Delay(200, token); continue; }
                if (j.Kind == "Ping")
                {
                    for (int i = 0; i < v.Pings.Count && !j.Paused; i++)
                    {
                        var row = v.Pings[i];
                        var output = await shell.MeasureAsync(row.Address, false, token);
                        token.ThrowIfCancellationRequested();
                        if (!j.Paused) { var result = RemoteCli.Ping(output); v.Pings[i] = row.Add(result.Reply, result.Rtt); }
                    }
                }
                else
                {
                    string output = await shell.MeasureAsync(j.Target, true, token);
                    token.ThrowIfCancellationRequested();
                    if (!j.Paused) ApplyTrace(j, output);
                }
                j.Next = Environment.TickCount64 + 1000L * Math.Clamp(j.Kind == "Ping" ? v.PingInterval : v.TraceInterval, 1, 60);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested) j.LastError = ex is InvalidDataException or TimeoutException or InvalidOperationException
                ? ex.Message : "SSH disconnected or session unavailable. Last results retained.";
        }
        finally
        {
            Sessions.Remove(j);
            j.Cancel.Dispose();
            v.State = j.LastError == null ? "Disconnected" : "Check session log";
            var end = j.LastError ?? "Closed";
            if (j.Kind == "Ping") v.PingStatus = end;
            if (j.Kind == "Trace") v.TraceStatus = end;
            Log(j, j.Kind == "Test" && j.Opened != null && j.LastError == null ? "SSH test passed · closed" : end);
            Tick();
        }
    }

    private static void ApplyTrace(RemoteJob j, string output)
    {
        var v = j.Device;
        var rows = j.Route.Apply(RemoteCli.Trace(output, j.Target), DateTimeOffset.Now);
        j.Baseline ??= rows;
        var chosen = v.SelectedHop?.Hop ?? 1;
        v.Raw = output;
        v.Path = $"Round {j.Route.Rounds}  ·  {v.Name}  →  " + string.Join("  →  ", rows.Where(r => r.Status != "Not sampled").Select(r => r.Address)) +
            (rows.Any(r => r.Status == "Reached") ? "  ·  Destination replied" : "  ·  Destination not confirmed");
        v.Comparison.Clear();
        foreach (var r in rows)
        {
            var prior = j.Baseline.FirstOrDefault(h => h.Hop == r.Hop);
            v.Comparison.Add($"Hop {r.Hop}    {prior?.Address ?? "—"} → {r.Address}      {prior?.Last} → {r.Last} ms");
            if (r.History.FirstOrDefault() is { } change && change.Round == j.Route.Rounds)
                v.Event($"Hop {r.Hop} · {change.Previous} → {change.Address} · {change.Observation}");
            if (v.Hops.Count < r.Hop) v.Hops.Add(r); else v.Hops[r.Hop - 1] = r;
        }
        v.SelectedHop = rows[chosen - 1];
    }
}

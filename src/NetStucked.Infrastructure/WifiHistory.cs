using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading.Channels;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed class WifiHistory(IWifiService wifi, WifiHistoryStore store) : IAsyncDisposable
{
    private sealed class ManualAttempt(WifiNetworkKey key)
    {
        public WifiNetworkKey Key { get; } = key;
        public int Matched;
    }
    private readonly ConcurrentDictionary<Guid, ManualAttempt> _manual = new();
    private readonly ConcurrentDictionary<Guid, WifiLinkEvent> _latest = new();
    private readonly Channel<WifiLinkEvent> _events = Channel.CreateBounded<WifiLinkEvent>(64);
    private readonly CancellationTokenSource _stop = new();
    private Task _worker = Task.CompletedTask;
    private int _started;
    private int _stopped;
    private volatile string _storageWarning = "";
    private volatile string _listenerWarning = "";
    public string Warning => string.Join(" ", new[] { _storageWarning, _listenerWarning }.Where(x => x.Length > 0));

    public void Start()
    {
        if (wifi is IWifiInfoSource source && Interlocked.Exchange(ref _started, 1) == 0)
            _worker = Task.Run(() => ObserveAsync(source));
    }

    public async Task StopAsync()
    {
        if (Interlocked.Exchange(ref _stopped, 1) == 0)
        {
            _stop.Cancel();
            _events.Writer.TryComplete();
        }
        await _worker.ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync().ConfigureAwait(false);
        _stop.Dispose();
    }

    public async Task<IReadOnlyList<WifiAttempt>> ReadAsync(WifiNetworkKey key, CancellationToken token)
    {
        try { return await Task.Run(() => store.ReadAsync(key, token), token).ConfigureAwait(false); }
        catch (Exception ex) when (StorageError(ex))
        {
            _storageWarning = "Could not read Wi-Fi history. Existing data was preserved.";
            return [];
        }
    }

    private static bool StorageError(Exception ex) => ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException;
    private static bool PlatformError(Exception ex) => ex is InvalidOperationException or ArgumentException or Win32Exception or
        NetworkInformationException or NotSupportedException or IOException or UnauthorizedAccessException or
        DllNotFoundException or EntryPointNotFoundException or OverflowException or System.Security.SecurityException;

    private async Task PersistAsync(WifiAttempt entry)
    {
        try
        {
            await Task.Run(() => store.SaveAsync(entry)).ConfigureAwait(false);
            _storageWarning = "";
        }
        catch (Exception ex) when (StorageError(ex))
        {
            _storageWarning = "Could not save this Wi-Fi attempt. Existing data was preserved.";
        }
    }

    public async Task<WifiLinkInfo?> CurrentAsync(WifiNetworkKey key, CancellationToken token)
    {
        if (wifi is not IWifiInfoSource source || key.Profile.Length == 0) return null;
        try { return await source.GetDetailsAsync(key, token).ConfigureAwait(false); }
        catch (Exception ex) when (PlatformError(ex)) { return null; }
    }

    // Capture synchronously at Report time. UI progress is posted asynchronously and may arrive after completion.
    private sealed class Recorder(IProgress<WifiCheckpoint> display) : IProgress<WifiCheckpoint>
    {
        private readonly ConcurrentDictionary<WifiStage, WifiCheckpoint> _last = new();
        public void Report(WifiCheckpoint value)
        {
            _last.AddOrUpdate(value.Stage, value, (_, prior) =>
                prior.State == WifiCheckpointState.Running && value.State == WifiCheckpointState.Running ? value with { Elapsed = prior.Elapsed } :
                prior.State == WifiCheckpointState.Running && value.State is WifiCheckpointState.Passed or WifiCheckpointState.Failed or WifiCheckpointState.Unknown &&
                value.Elapsed >= prior.Elapsed ? value with { ObservedDuration = value.Elapsed - prior.Elapsed } : value);
            display.Report(value);
        }
        public WifiCheckpoint[] Snapshot() => _last.Values.OrderBy(c => c.Stage)
            .Select(c => c.State == WifiCheckpointState.Running
                ? c with { State = WifiCheckpointState.Unknown, Evidence = "No final result was observed." } : c).ToArray();
    }

    public async Task<WifiConnectionResult> ConnectAsync(IWifiConnectionDiagnostics diagnostics, Guid adapter,
        WifiProfile profile, IProgress<WifiCheckpoint> display, CancellationToken token, bool recheck = false)
    {
        var key = WifiNetworkKey.For(adapter, profile);
        var started = DateTimeOffset.Now;
        var recorder = new Recorder(display);
        WifiConnectionResult? result = null;
        if (!_manual.TryAdd(adapter, new(key))) throw new InvalidOperationException("An attempt is already being recorded.");
        try
        {
            result = recheck ? await diagnostics.RecheckAsync(adapter, profile, recorder, token).ConfigureAwait(false)
                : await diagnostics.ConnectWithTimelineAsync(adapter, profile, recorder, token).ConfigureAwait(false);
            return result;
        }
        finally
        {
            try
            {
                var steps = recorder.Snapshot();
                bool ipConfirmed = steps.Any(c => c.Stage == WifiStage.Ip && c.State == WifiCheckpointState.Passed);
                var details = result?.Sample ?? (result?.Connected == true && ipConfirmed && !result.CapturedAtIp
                    ? await CurrentAsync(key, CancellationToken.None).ConfigureAwait(false) : null);
                var outcome = result?.Connected == true ? ipConfirmed ? WifiOutcome.Connected : WifiOutcome.LinkOnly :
                    token.IsCancellationRequested ? WifiOutcome.Stopped :
                    steps.Any(c => c.State == WifiCheckpointState.Failed) ? WifiOutcome.Failed : WifiOutcome.Unconfirmed;
                string summary = result?.Summary ?? (token.IsCancellationRequested ? "Observation stopped." : "No final Windows result.");
                if (details is null && ipConfirmed && result is { Connected: true, Ip.HasUsableAddress: true })
                {
                    // A roam or loss of access can prevent a second reading. Retain only the confirmed timeline sample.
                    var ip = result.Ip;
                    details = new()
                    {
                        IPv4 = string.Join(", ", ip.Addresses.Where(a => a.AddressFamily == AddressFamily.InterNetwork)),
                        IPv6 = string.Join(", ", ip.Addresses.Where(a => a.AddressFamily == AddressFamily.InterNetworkV6 && !a.IsIPv6LinkLocal)),
                        LinkLocal = string.Join(", ", ip.Addresses.Where(a => a.IsIPv6LinkLocal)),
                        Gateway = string.Join(", ", ip.Gateways), Dns = string.Join(", ", ip.DnsServers), HasUsableAddress = true
                    };
                    summary += " IP values from the connection timeline. Additional adapter details unavailable.";
                }
                var attempt = new WifiAttempt(Guid.NewGuid(), key, started, DateTimeOffset.Now, recheck ? "Ping recheck" : "NetStucked", outcome,
                    summary, profile.Cipher, profile.Eap, details, steps) { Measurements = result?.Measurements };
                await PersistAsync(attempt).ConfigureAwait(false);
                if (result is not null) result.Record = attempt;
            }
            finally { _manual.TryRemove(adapter, out _); }
        }
    }

    private void Receive(WifiLinkEvent evt)
    {
        if (_stop.IsCancellationRequested) return;
        _latest.TryRemove(evt.Adapter, out _);
        if (evt.Disconnected || evt.SsidHex.Length == 0) return;
        // Consume only the matching completion. A subsequent Windows reconnect is a distinct attempt.
        if (_manual.TryGetValue(evt.Adapter, out var active) && evt.Profile == active.Key.Profile && evt.SsidHex == active.Key.SsidHex &&
            Interlocked.Exchange(ref active.Matched, 1) == 0) return;
        _latest[evt.Adapter] = evt;
        if (!_events.Writer.TryWrite(evt))
        {
            _latest.TryRemove(new KeyValuePair<Guid, WifiLinkEvent>(evt.Adapter, evt));
            _listenerWarning = "Windows events arrived too quickly. Some attempts may be missing.";
        }
    }

    private async Task ObserveAsync(IWifiInfoSource source)
    {
        try
        {
            using var subscription = source.Subscribe(Receive);
            await foreach (var evt in _events.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                try { await CaptureWindowsAsync(evt).ConfigureAwait(false); }
                catch (Exception ex) when (PlatformError(ex))
                { _listenerWarning = "Windows could not provide details for a Wi-Fi event."; }
                finally { _latest.TryRemove(new KeyValuePair<Guid, WifiLinkEvent>(evt.Adapter, evt)); }
            }
        }
        catch (Exception ex) when (PlatformError(ex))
        { _listenerWarning = "Windows Wi-Fi notifications unavailable. Only in-app attempts will be recorded."; }
    }

    private async Task CaptureWindowsAsync(WifiLinkEvent evt)
    {
        // No scan, gateway test, authentication or credential lookup on passive notifications.
        WifiSnapshot? snapshot = null;
        try { snapshot = await wifi.ReadAsync(evt.Adapter, CancellationToken.None).ConfigureAwait(false); }
        catch (Exception ex) when (PlatformError(ex))
        { _listenerWarning = "Windows could not identify the security profile for a Wi-Fi event."; }
        var profile = snapshot?.Profiles.FirstOrDefault(p => p.Name == evt.Profile && p.SsidHex == evt.SsidHex);
        var network = snapshot?.Networks.FirstOrDefault(n => n.SsidHex == evt.SsidHex && n.ProfileName == evt.Profile);
        var key = new WifiNetworkKey(evt.Adapter, evt.Profile, evt.SsidHex, profile?.Security ?? network?.Security ?? "");
        WifiLinkInfo? details = null;
        if (evt.Reason == 0)
        {
            for (int i = 0; i < 19 && !_stop.IsCancellationRequested && ReferenceEquals(_latest.GetValueOrDefault(evt.Adapter), evt); i++)
            {
                if (i > 0)
                {
                    try { await Task.Delay(1000, _stop.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
                if (!ReferenceEquals(_latest.GetValueOrDefault(evt.Adapter), evt)) break;
                var sample = await CurrentAsync(key, CancellationToken.None).ConfigureAwait(false);
                if (!ReferenceEquals(_latest.GetValueOrDefault(evt.Adapter), evt)) break;
                if (sample is not null) details = sample;
                if (i > 0 && sample?.HasUsableAddress == true && (sample.DhcpEnabled != true || sample.IPv4.Length > 0)) break;
            }
        }
        var outcome = evt.Reason != 0 ? WifiOutcome.Failed : details?.HasUsableAddress == true ? WifiOutcome.Connected : WifiOutcome.LinkOnly;
        string summary = evt.Reason != 0 ? $"Windows reported a connection failure (WLAN 0x{evt.Reason:X8})." :
            outcome == WifiOutcome.Connected ? "Windows reported a connection. Adapter addresses observed, gateway not tested." :
            "Windows reported a connection. Usable IP not confirmed.";
        await PersistAsync(new(Guid.NewGuid(), key, evt.At, DateTimeOffset.Now, "Windows", outcome,
            summary, profile?.Cipher ?? network?.Cipher ?? "", profile?.Eap ?? "", details, [])).ConfigureAwait(false);
    }
}

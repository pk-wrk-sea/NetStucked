using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Channels;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed partial class WindowsWifiService
{
    public Task<WifiConnectionResult> ConnectWithTimelineAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, CancellationToken token) => RunTimelineAsync(adapter, profile, progress, false, token);

    public Task<WifiConnectionResult> RecheckAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, CancellationToken token) => RunTimelineAsync(adapter, profile, progress, true, token);

    private async Task<WifiConnectionResult> RunTimelineAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, bool recheck, CancellationToken token)
    {
        await _mutation.WaitAsync(token).ConfigureAwait(false);
        try
        {
            return await Task.Run(() => OperatingSystem.IsWindows()
                ? ObserveConnectionAsync(adapter, profile, progress, recheck, token)
                : throw new PlatformNotSupportedException("Windows WLAN is required."), token).ConfigureAwait(false);
        }
        finally { _mutation.Release(); }
    }

    [SupportedOSPlatform("windows")]
    private static async Task<WifiConnectionResult> ObserveConnectionAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, bool recheck, CancellationToken token)
    {
        var timeline = new ConnectionProgress(progress);
        timeline.Set(WifiStage.Request, WifiCheckpointState.Running, "Preparing this Windows WLAN profile.");
        var fresh = Read(adapter, token).Profiles.FirstOrDefault(item => item.Name == profile.Name);
        if (fresh is null || !fresh.MatchesConfiguration(profile))
        {
            timeline.Set(WifiStage.Request, WifiCheckpointState.Failed, "The selected Windows profile changed. Refresh the profile list.");
            return new(false, AdapterIpConfiguration.Empty, "Windows profile changed. Select the updated card.");
        }
        using var handle = Open();
        bool alreadyConnected = CurrentProfile(handle.Handle, adapter) == profile.Name;
        if (recheck && !alreadyConnected)
            return new(false, AdapterIpConfiguration.Empty, "The selected profile is no longer connected.");
        var baseline = ReadAssignableIp(adapter);
        if (profile.Eap == "—") timeline.Set(WifiStage.Authentication, WifiCheckpointState.Skipped, "This profile does not use 802.1X.");

        var observations = Channel.CreateBounded<WlanEvidence>(new BoundedChannelOptions(96) { FullMode = BoundedChannelFullMode.DropOldest });
        var armedAt = DateTimeOffset.UtcNow;
        using var audit = alreadyConnected ? null : WatchWlanEvents(adapter, profile, armedAt, observations.Writer);
        const uint acm = 8;
        NotificationCallback callback = (ref Notification n, IntPtr _) =>
        {
            // Copy only documented fixed fields while the callback owns the native buffer.
            if (n.Source != acm || n.Adapter != adapter || n.Code is not (10 or 11 or 21) ||
                n.Data == IntPtr.Zero || n.Size < 564 || Marshal.PtrToStringUni(n.Data + 4, 256)?.TrimEnd('\0') != profile.Name) return;
            uint reason = unchecked((uint)Marshal.ReadInt32(n.Data, 560));
            observations.Writer.TryWrite(new(true, n.Code, reason));
        };
        bool registered = false;
        bool connected = alreadyConnected;
        try
        {
            if (!alreadyConnected)
            {
                Check(Native.WlanRegisterNotification(handle.Handle, acm, false, callback, IntPtr.Zero, IntPtr.Zero, out _));
                registered = true;
                token.ThrowIfCancellationRequested();
                var parameters = new ConnectionParameters { Mode = 0, Profile = profile.Name, BssType = 1 };
                uint requested = Native.WlanConnect(handle.Handle, ref adapter, ref parameters, IntPtr.Zero);
                if (requested != 0)
                {
                    timeline.Set(WifiStage.Request, WifiCheckpointState.Failed, Error(requested));
                    return new(false, AdapterIpConfiguration.Empty, "Windows rejected the connection request.");
                }
                var security = string.Join(" · ", new[] { fresh.Security, fresh.Cipher, fresh.Eap }.Where(s => s is not ("" or "—")));
                timeline.Set(WifiStage.Request, WifiCheckpointState.Passed, $"Windows accepted the request. Profile settings · {security}");
                if (audit is null) timeline.Set(WifiStage.Association, WifiCheckpointState.Unknown, "WLAN operational events are unavailable.");

                var deadline = Stopwatch.StartNew();
                string? lastFailure = null;
                while (!connected && deadline.Elapsed < TimeSpan.FromSeconds(35))
                {
                    token.ThrowIfCancellationRequested();
                    while (observations.Reader.TryRead(out var evidence))
                    {
                        if (!evidence.Native) { timeline.ApplyEvent(evidence.Code, evidence.Reason); continue; }
                        if (evidence.Code == 11)
                        {
                            lastFailure = FormatWlanReason(evidence.Reason);
                            continue;
                        }
                        if (evidence.Code != 10) continue;
                        if (evidence.Reason != 0)
                        {
                            // Allow completed operational events already being delivered to contribute to the final state.
                            await Task.Delay(250, token).ConfigureAwait(false);
                            DrainAudit(observations.Reader, timeline);
                            string failure = FormatWlanReason(evidence.Reason);
                            timeline.FinishLink(WifiCheckpointState.Failed, failure);
                            return new(false, AdapterIpConfiguration.Empty, "Windows reported a connection failure. " + failure);
                        }
                        connected = true;
                        break;
                    }
                    if (!connected) await Task.Delay(150, token).ConfigureAwait(false);
                }
                if (!connected)
                {
                    string detail = "Windows did not report a final result during the 35-second observation.";
                    if (lastFailure is not null) detail += " Last attempt: " + lastFailure;
                    timeline.FinishLink(WifiCheckpointState.Unknown, detail);
                    return new(false, AdapterIpConfiguration.Empty, detail);
                }
            }
            else timeline.Set(WifiStage.Request, WifiCheckpointState.Skipped, "The selected Windows profile is already connected.");

            timeline.Set(WifiStage.Link, WifiCheckpointState.Passed, "Windows confirmed the selected profile is connected.");
            timeline.Set(WifiStage.Ip, WifiCheckpointState.Running, "Waiting for an address on the selected Wi-Fi adapter.");
            var ip = AdapterIpConfiguration.Empty;
            var ipWatch = Stopwatch.StartNew();
            bool reusableAddress = alreadyConnected || !baseline.HasUsableAddress;
            bool usable = false;
            bool disconnected = false;
            while (ipWatch.Elapsed < TimeSpan.FromSeconds(18))
            {
                token.ThrowIfCancellationRequested();
                disconnected |= DrainAudit(observations.Reader, timeline);
                int? state = InterfaceState(handle.Handle, adapter);
                string? currentProfile = CurrentProfile(handle.Handle, adapter);
                if (disconnected || state != 1 || currentProfile is not null && currentProfile != profile.Name)
                {
                    if (disconnected || ipWatch.Elapsed >= TimeSpan.FromSeconds(1) || currentProfile is not null && currentProfile != profile.Name)
                    {
                        timeline.FinishLink(WifiCheckpointState.Failed, "The selected profile lost its Wi-Fi link before IP confirmation.");
                        timeline.Set(WifiStage.Ip, WifiCheckpointState.Unknown, "The selected link is no longer confirmed.");
                        return new(false, AdapterIpConfiguration.Empty, "The Wi-Fi link did not stay connected.");
                    }
                }
                else
                {
                    ip = ReadAssignableIp(adapter);
                    if (ip.HasUsableAddress && (reusableAddress || HasNewUsableAddress(ip, baseline))) { usable = true; break; }
                }
                await Task.Delay(350, token).ConfigureAwait(false);
            }
            if (DrainAudit(observations.Reader, timeline))
            {
                timeline.FinishLink(WifiCheckpointState.Failed, "Windows reported disconnection from the selected profile.");
                timeline.Set(WifiStage.Ip, WifiCheckpointState.Unknown, "The selected link is no longer confirmed.");
                return new(false, AdapterIpConfiguration.Empty, "The Wi-Fi link did not stay connected.");
            }
            timeline.FinishUnobserved();
            if (!usable)
            {
                string detail = ip.HasUsableAddress ? "Windows still reports an address present before this attempt. A new address was not confirmed." :
                    "No usable address was observed on the selected adapter in 18 seconds.";
                timeline.Set(WifiStage.Ip, WifiCheckpointState.Unknown, detail);
                timeline.Set(WifiStage.Gateway, WifiCheckpointState.Skipped, "No confirmed address for Ping.");
                return new(true, ip, "Wi-Fi connected. " + detail);
            }
            timeline.Set(WifiStage.Ip, WifiCheckpointState.Passed, "Windows reports usable address configuration on this adapter.");
            var key = WifiNetworkKey.For(adapter, profile);
            var link = VerifiedLink(handle.Handle, key);
            WifiLinkInfo? sample;
            try { sample = ReadDetails(key, token); }
            catch (Exception e) when (e is NetworkInformationException or InvalidOperationException or System.ComponentModel.Win32Exception
                or UnauthorizedAccessException or NotSupportedException) { sample = null; }
            if (sample is not null && (link is not { } before ||
                VerifiedLink(handle.Handle, key) is not { } after || !before.Bssid.SequenceEqual(after.Bssid) ||
                ReadAssignableIp(adapter).Identity != ip.Identity)) sample = null;
            bool Stable() => !DrainAudit(observations.Reader, timeline) && link is { } initial &&
                VerifiedLink(handle.Handle, key) is { } now && initial.Bssid.SequenceEqual(now.Bssid) &&
                ReadAssignableIp(adapter).Identity == ip.Identity;
            var measurements = await WifiLatency.CheckAsync(ip, Stable, round =>
                timeline.Set(WifiStage.Gateway, WifiCheckpointState.Running,
                    $"Ping · {round} / 5 s · Gateway, google.com and 1.1.1.1", string.Join(", ", ip.Addresses)), token);
            if (measurements is null)
            {
                const string changed = "Wi-Fi path changed or could not be verified. Ping results discarded.";
                timeline.Set(WifiStage.Gateway, WifiCheckpointState.Unknown, changed);
                return new(true, ip, changed) { Sample = sample, CapturedAtIp = true };
            }
            string message = $"{measurements.Status} · Gateway {measurements.Gateway} · Google {measurements.Google} · 1.1.1.1 {measurements.Cloudflare}";
            timeline.Set(WifiStage.Gateway, measurements.Google.Replies > 0 && measurements.Cloudflare.Replies > 0 &&
                measurements.Gateway.Replies > 0 ? WifiCheckpointState.Passed : WifiCheckpointState.Unknown, message);
            return new(true, ip, "Wi-Fi connected · IP assigned · " + measurements.Status)
                { Measurements = measurements, Sample = sample, CapturedAtIp = true };
        }
        finally
        {
            if (registered) Native.WlanRegisterNotification(handle.Handle, 0, false, null, IntPtr.Zero, IntPtr.Zero, out _);
            GC.KeepAlive(callback);
        }
    }

    internal static bool HasNewUsableAddress(AdapterIpConfiguration current, AdapterIpConfiguration baseline) =>
        (current with { Addresses = current.Addresses.Except(baseline.Addresses).ToArray() }).HasUsableAddress;

    [SupportedOSPlatform("windows")]
    private static AdapterIpConfiguration ReadAssignableIp(Guid adapter)
    {
        var network = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(item => Guid.TryParse(item.Id, out var id) && id == adapter);
        if (network is null || network.OperationalStatus != OperationalStatus.Up) return AdapterIpConfiguration.Empty;
        var properties = network.GetIPProperties();
        var addresses = new List<IPAddress>();
        foreach (var entry in properties.UnicastAddresses)
        {
            if (entry.DuplicateAddressDetectionState is DuplicateAddressDetectionState.Preferred or DuplicateAddressDetectionState.Deprecated &&
                !IPAddress.IsLoopback(entry.Address)) addresses.Add(entry.Address);
        }
        return new(network.Supports(NetworkInterfaceComponent.IPv4) ? properties.GetIPv4Properties().Index : 0,
            network.Supports(NetworkInterfaceComponent.IPv6) ? properties.GetIPv6Properties().Index : 0,
            addresses,
            properties.GatewayAddresses.Select(address => address.Address).ToArray(), properties.DnsAddresses.ToArray());
    }

    private static int? InterfaceState(IntPtr handle, Guid adapter)
    {
        if (Native.WlanQueryInterface(handle, ref adapter, 6, IntPtr.Zero, out uint size, out var data, out _) != 0) return null;
        try { return size >= sizeof(int) ? Marshal.ReadInt32(data) : null; }
        finally { Native.WlanFreeMemory(data); }
    }

    private static string? CurrentProfile(IntPtr handle, Guid adapter)
    {
        if (Native.WlanQueryInterface(handle, ref adapter, 7, IntPtr.Zero, out uint size, out var data, out _) != 0) return null;
        try
        {
            if (size < Marshal.SizeOf<ConnectionAttributes>()) return null;
            var value = Marshal.PtrToStructure<ConnectionAttributes>(data);
            return value.State == 1 ? value.Profile : null;
        }
        finally { Native.WlanFreeMemory(data); }
    }

    [SupportedOSPlatform("windows")]
    private static EventLogWatcher? WatchWlanEvents(Guid adapter, WifiProfile profile, DateTimeOffset armedAt, ChannelWriter<WlanEvidence> writer)
    {
        EventLogWatcher? watcher = null;
        try
        {
            const string channel = "Microsoft-Windows-WLAN-AutoConfig/Operational";
            const string filter = "*[System[(EventID=11000 or EventID=11001 or EventID=11002 or EventID=11003 or EventID=11005 or EventID=11006 or EventID=12011 or EventID=12012 or EventID=12013)]]";
            watcher = new(new EventLogQuery(channel, PathType.LogName, filter));
            watcher.EventRecordWritten += (_, args) =>
            {
                using var record = args.EventRecord;
                if (record is null) return;
                try
                {
                    if (record.TimeCreated is not { } time || new DateTimeOffset(time) < armedAt) return;
                    var data = record.Properties;
                    // Provider schema: Interface GUID at field 2 and SSID at field 4 for these IDs.
                    if (data.Count < 4 || !Guid.TryParse(data[1].Value?.ToString(), out var id) || id != adapter ||
                        !MatchesEventSsid(data[3].Value, profile.Ssid, profile.SsidHex)) return;
                    writer.TryWrite(new(false, (uint)record.Id, 0));
                }
                catch (EventLogException) { }
            };
            watcher.Enabled = true;
            return watcher;
        }
        catch (Exception error) when (error is EventLogException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            watcher?.Dispose();
            return null;
        }
    }

    internal static bool MatchesEventSsid(object? value, string ssid, string ssidHex) => value switch
    {
        byte[] bytes => Convert.ToHexString(bytes) == ssidHex,
        string text => string.Equals(text, ssid, StringComparison.Ordinal),
        _ => false
    };

    private static string FormatWlanReason(uint code) => code == 0 ? "Windows gave no reason code." :
        $"{Reason(code).Trim()} (WLAN 0x{code:X8})";

    private static bool DrainAudit(ChannelReader<WlanEvidence> reader, ConnectionProgress progress)
    {
        bool disconnected = false;
        while (reader.TryRead(out var evidence))
        {
            if (!evidence.Native) progress.ApplyEvent(evidence.Code, evidence.Reason);
            else if (evidence.Code == 21) disconnected = true;
        }
        return disconnected;
    }

    private readonly record struct WlanEvidence(bool Native, uint Code, uint Reason);

    private sealed class ConnectionProgress(IProgress<WifiCheckpoint> progress)
    {
        private readonly Dictionary<WifiStage, WifiCheckpointState> _states = [];
        private readonly Stopwatch _watch = Stopwatch.StartNew();

        public void Set(WifiStage stage, WifiCheckpointState state, string evidence, string? address = null)
        {
            _states[stage] = state;
            progress.Report(new(stage, state, _watch.Elapsed, evidence) { Address = address });
        }

        public void ApplyEvent(uint code, uint reason)
        {
            var change = code switch
            {
                11000 => (WifiStage.Association, WifiCheckpointState.Running),
                11001 => (WifiStage.Association, WifiCheckpointState.Passed),
                11002 => (WifiStage.Association, WifiCheckpointState.Failed),
                12011 => (WifiStage.Authentication, WifiCheckpointState.Running),
                12012 => (WifiStage.Authentication, WifiCheckpointState.Passed),
                12013 => (WifiStage.Authentication, WifiCheckpointState.Failed),
                11003 => (WifiStage.Link, WifiCheckpointState.Running),
                11005 => (WifiStage.Link, WifiCheckpointState.Running),
                11006 => (WifiStage.Link, WifiCheckpointState.Failed),
                _ => (WifiStage.Request, WifiCheckpointState.Pending)
            };
            if (change.Item2 == WifiCheckpointState.Pending || _states.GetValueOrDefault(change.Item1) == WifiCheckpointState.Skipped ||
                change.Item1 == WifiStage.Link && _states.GetValueOrDefault(WifiStage.Link) == WifiCheckpointState.Passed) return;
            string message = code == 11005 ? "Windows reported wireless security success. Waiting for the link." : "WLAN-AutoConfig event " + code;
            if (reason != 0) message += " · " + FormatWlanReason(reason);
            Set(change.Item1, change.Item2, message);
        }

        public void FinishLink(WifiCheckpointState state, string detail)
        {
            Set(WifiStage.Link, state, detail);
            FinishUnobserved();
        }

        public void FinishUnobserved()
        {
            foreach (var stage in new[] { WifiStage.Association, WifiStage.Authentication })
            {
                if (_states.GetValueOrDefault(stage) is WifiCheckpointState.Pending or WifiCheckpointState.Running)
                    Set(stage, WifiCheckpointState.Unknown, "Windows did not provide a correlated final event for this step.");
            }
        }
    }
}

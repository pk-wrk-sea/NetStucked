using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace NetStucked.Core;

public enum CiscoPlatform { IOS, IOSXE, NXOS, IOSXR }
public sealed record RemoteProfile(Guid Id, string Name, string Address, int Port, CiscoPlatform Platform,
    string Username, string Source = "", string Vrf = "", string Fingerprint = "")
{
    public override string ToString() => Name;
    public void Validate()
    {
        if (Id == Guid.Empty || !Enum.IsDefined(Platform) || !RemoteCli.IsHost(Address) || Port is < 1 or > 65535 ||
            string.IsNullOrWhiteSpace(Name) || Name.Length > 48 || Name.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(Username) || Username.Length > 128 || Username.Any(char.IsControl) ||
            Source == null || Vrf == null || Fingerprint == null ||
            Source.Length > 0 && !Regex.IsMatch(Source, @"\A[A-Za-z0-9][A-Za-z0-9_./:-]{0,47}\z") ||
            Vrf.Length > 0 && !Regex.IsMatch(Vrf, @"\A[A-Za-z0-9][A-Za-z0-9_.:-]{0,47}\z"))
            throw new ArgumentException("Check device name, management IPv4, SSH port, username, source and VRF. Use a single interface name or IPv4.");
    }
}

public sealed class UnknownRemoteKey(string fingerprint) : Exception("Verify the SSH host key before authentication.")
{
    public string Fingerprint { get; } = fingerprint;
}
public interface IRemoteTransport
{
    Task<IRemoteShell> ConnectAsync(RemoteProfile profile, CancellationToken token);
}
public interface IRemoteShell : IAsyncDisposable
{
    bool Connected { get; }
    Task<string> MeasureAsync(string target, bool trace, CancellationToken token);
}

public sealed record HopReply(int Hop, string? Address, double? Rtt, string Status);
public sealed record RemoteChange(DateTimeOffset At, int Round, string Previous, string Address,
    double? PreviousMs, double? NewMs, int Skipped, string Observation)
{
    public double? Delta => NewMs - PreviousMs;
}
public sealed record RemoteHop(int Hop, string Address, double? Last, double? Average, int Received, int Sent,
    int Timeouts, string Status, int RouteChanges, DateTimeOffset? LastRouteChange, RemoteChange[] History)
{
    public string Timeout => $"{100d * Timeouts / Sent:F1}%";
    public string LastChangeText => LastRouteChange?.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") ?? "—";
}

public sealed class RemoteRoute
{
    private sealed class State
    {
        internal int Sent, Received, Timeouts, Samples, Changes, LastRound;
        internal string? Initial, Last;
        internal double Sum;
        internal double? Rtt;
        internal readonly List<RemoteChange> History = [];
    }
    private readonly Dictionary<int, State> _byTtl = [];
    public int Rounds { get; private set; }

    // Only complete, prompt-terminated observations enter this method.
    public RemoteHop[] Apply(IReadOnlyList<HopReply> replies, DateTimeOffset at)
    {
        if (replies.Count is < 1 or > 64 || replies.Where((r, i) => r.Hop != i + 1).Any())
            throw new InvalidDataException("Incomplete trace.");
        Rounds++;
        foreach (var r in replies)
        {
            if (!_byTtl.TryGetValue(r.Hop, out var s)) _byTtl.Add(r.Hop, s = new());
            s.Sent++;
            if (r.Address is not { } ip)
            {
                if (r.Status == "Timeout") s.Timeouts++;
                continue;
            }
            s.Received++;
            if (r.Rtt is double ms) { s.Sum += ms; s.Samples++; }
            s.Initial ??= ip;
            if (s.Last is { } prior && prior != ip)
            {
                var alternating = s.History.FirstOrDefault() is { } last && last.Round == Rounds - 1 &&
                    last.Previous == ip && last.Skipped == 0;
                s.Changes++;
                s.History.Insert(0, new(at, Rounds, prior, ip, s.Rtt, r.Rtt, Rounds - s.LastRound - 1,
                    alternating ? "Possible ECMP" : ip == s.Initial ? "Original IP" : "Different IP"));
                if (s.History.Count > 120) s.History.RemoveAt(120);
            }
            s.Last = ip; s.Rtt = r.Rtt; s.LastRound = Rounds;
        }
        return _byTtl.OrderBy(k => k.Key).Select(pair =>
        {
            var s = pair.Value;
            var current = replies.ElementAtOrDefault(pair.Key - 1);
            return new RemoteHop(pair.Key, current?.Address ?? "—", current?.Rtt, s.Samples == 0 ? null : s.Sum / s.Samples,
                s.Received, s.Sent, s.Timeouts, current?.Status ?? "Not sampled", s.Changes, s.History.FirstOrDefault()?.At, [.. s.History]);
        }).ToArray();
    }
}

public static class RemoteCli
{
    public static bool IsHost(string? value) => IPAddress.TryParse(value, out var ip) &&
        ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && ip.ToString() == value &&
        ip.GetAddressBytes()[0] is > 0 and < 224;

    public static string Command(RemoteProfile profile, string target, bool trace)
    {
        profile.Validate();
        if (!IsHost(target)) throw new ArgumentException("Specify a single unicast IPv4 address.");
        var vrf = profile.Vrf is "" or "default" ? "" : " vrf " + profile.Vrf;
        var source = profile.Source == "" ? "" : " source " + profile.Source;
        if (profile.Platform == CiscoPlatform.NXOS)
        {
            if (profile.Source != "" && !IsHost(profile.Source)) source = " source-interface " + profile.Source;
            return trace ? $"traceroute {target}{source} timeout 1 probe 1{vrf}" :
                $"ping {target}{source} count 1 timeout 1{vrf}";
        }
        return trace ? $"traceroute{vrf} {target}{source} numeric timeout 1 probe 1" :
            $"ping{vrf} {target}{source} repeat 1 timeout 1";
    }

    private static double Number(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    public static (bool Reply, double? Rtt) Ping(string text)
    {
        var ios = Regex.Match(text, @"\(([01])/1\)");
        var nx = Regex.Match(text, @"1 packets? transmitted,\s*([01]) (?:packets? )?received");
        var result = ios.Success ? ios : nx;
        if (!result.Success) throw new InvalidDataException("No single-probe ping summary. Check platform, source, VRF and CLI permission.");
        if (result.Groups[1].Value == "0") return (false, null);
        var t = Regex.Match(text, @"(?:min/avg/max[^=\r\n]*=\s*[\d.]{1,16}/|time=)(\d{1,8}(?:\.\d+)?)");
        return (true, t.Success ? Number(t.Groups[1].Value) : null);
    }
    public static HopReply[] Trace(string text, string target)
    {
        List<HopReply> hops = [];
        foreach (var line in text.Split('\n'))
        {
            var match = Regex.Match(line, @"^\s*(\d{1,2})\s+(.+)");
            if (!match.Success) continue;
            int hop = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            string body = match.Groups[2].Value.Trim();
            if (hop != hops.Count + 1 || hop > 64) throw new InvalidDataException("Unexpected hop numbering.");
            if (body == "*") { hops.Add(new(hop, null, null, "Timeout")); continue; }
            var addr = Regex.Matches(body, @"(?<![\d.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])")
                .Select(m => m.Value).Where(IsHost).Distinct().ToArray();
            var rtts = Regex.Matches(body, @"(?<![<\d.])(\d{1,8}(?:\.\d+)?)\s*m(?:sec|s)\b", RegexOptions.IgnoreCase);
            if (addr.Length != 1 || rtts.Count > 1 || body.Contains('*'))
            {
                if (addr.Length == 0 && !body.StartsWith('!')) throw new InvalidDataException("Unknown hop response.");
                hops.Add(new(hop, null, null, addr.Length > 0 ? "Multiple replies" : "Unreachable")); continue;
            }
            double? ms = rtts.Count == 1 ? Number(rtts[0].Groups[1].Value) : null;
            string status = body.Contains('!') ? "Unreachable" : addr[0] == target ? "Reached" : "Reply";
            hops.Add(new(hop, addr[0], ms, status));
        }
        return hops.Count > 0 ? [.. hops] : throw new InvalidDataException("No trace hops. Check CLI permission, platform, source and VRF.");
    }
}

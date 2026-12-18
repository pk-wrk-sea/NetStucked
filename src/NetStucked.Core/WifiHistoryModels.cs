namespace NetStucked.Core;

// Windows can have multiple profiles with the same display SSID and different security.
public sealed record WifiNetworkKey(Guid Adapter, string Profile, string SsidHex, string Security)
{
    public static WifiNetworkKey For(Guid adapter, WifiProfile profile) =>
        new(adapter, profile.Name, profile.SsidHex, profile.Security);

    public static WifiNetworkKey For(Guid adapter, WifiCard card) =>
        new(adapter, card.Profile?.Name ?? "", card.SsidHex, card.Security);
}

// Storage is deliberately independent of WLAN XML, user data, and the credential vault.
public sealed record WifiLinkInfo
{
    public string Host { get; init; } = "";
    public string Adapter { get; init; } = "";
    public string Interface { get; init; } = "";
    public string ClientMac { get; init; } = "";
    public string Bssid { get; init; } = "";
    public int? Signal { get; init; }
    public string BandChannel { get; init; } = "";
    public string Radio { get; init; } = "";
    public string Rates { get; init; } = "";
    public string IPv4 { get; init; } = "";
    public string Mask { get; init; } = "";
    public string IPv6 { get; init; } = "";
    public string LinkLocal { get; init; } = "";
    public string AddressSource { get; init; } = "";
    public string Gateway { get; init; } = "";
    public bool? DhcpEnabled { get; init; }
    public string DhcpServer { get; init; } = "";
    public DateTimeOffset? Obtained { get; init; }
    public DateTimeOffset? Expires { get; init; }
    public string Dns { get; init; } = "";
    public string Suffix { get; init; } = "";
    public bool HasUsableAddress { get; init; }
}

public enum WifiOutcome { Connected, LinkOnly, Failed, Unconfirmed, Stopped }
public sealed record WifiAttempt(Guid Id, WifiNetworkKey Key, DateTimeOffset Started, DateTimeOffset Captured,
    string Source, WifiOutcome Outcome, string Summary, string Cipher, string Eap,
    WifiLinkInfo? Details, WifiCheckpoint[] Checkpoints)
{
    public WifiMeasurements? Measurements { get; init; }
}

public sealed record WifiEcho(string Target, int Attempts, int Replies, double? AverageMs)
{
    public override string ToString() => Attempts == 0 ? "Not tested" :
        (AverageMs is double ms ? $"Avg {ms:0.0} ms" : "No reply") + $" · {Replies}/{Attempts}";
}

public sealed record WifiMeasurements(string PublicIp, WifiEcho Gateway, WifiEcho Google, WifiEcho Cloudflare)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string Status => (Google.Replies > 0, Cloudflare.Replies > 0) switch
    {
        (true, true) => "Internet connected",
        (false, false) => "Internet unconfirmed",
        _ => "Partial reachability"
    };
}

public sealed record WifiLinkEvent(Guid Adapter, string Profile, string SsidHex, DateTimeOffset At, uint Reason, bool Disconnected);

public interface IWifiInfoSource
{
    Task<WifiLinkInfo?> GetDetailsAsync(WifiNetworkKey key, CancellationToken token);
    IDisposable Subscribe(Action<WifiLinkEvent> receive);
}

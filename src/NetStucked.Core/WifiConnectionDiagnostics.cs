namespace NetStucked.Core;

public enum WifiStage { Request, Association, Authentication, Link, Ip, Gateway }
public enum WifiCheckpointState { Pending, Running, Passed, Failed, Unknown, Skipped }

public sealed record WifiCheckpoint(WifiStage Stage, WifiCheckpointState State, TimeSpan Elapsed, string Evidence)
{
    [System.Text.Json.Serialization.JsonIgnore] public string? Address { get; init; }
    public TimeSpan? ObservedDuration { get; init; }
}

public sealed record WifiConnectionResult(bool Connected, AdapterIpConfiguration Ip, string Summary)
{
    [System.Text.Json.Serialization.JsonIgnore] public WifiAttempt? Record { get; set; }
    public WifiMeasurements? Measurements { get; init; }
    public bool CapturedAtIp { get; init; }
    public WifiLinkInfo? Sample { get; init; }
}

public interface IWifiConnectionDiagnostics
{
    Task<WifiConnectionResult> RecheckAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, CancellationToken token) => throw new InvalidOperationException("Recheck unavailable.");
    Task<WifiConnectionResult> ConnectWithTimelineAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, CancellationToken token);
}

public sealed record WifiCard(string Ssid, string Security, string Eap, WifiProfile? Profile, int? Signal,
    string Availability, bool Connected, bool Connectable, bool HasSavedAccount)
{
    public string Method => Profile?.Personal == true ? "PSK" : Eap;
    public bool HasProfile => Profile is not null;
    public string ActionName => (Connected ? "Details for " : NeedsWindowsProfile ? "Windows setup for " : "Connect to ") + Ssid;
    public bool Actionable => Connectable || Connected || NeedsWindowsProfile;
    public string Address { get; init; } = "";
    public string StateLabel => Connected && Address.Length > 0 ? "Connected · " + Address : Availability;
    public bool CanSaveAccount => Profile?.CanSaveAccount == true;
    public string SsidHex { get; init; } = Profile?.SsidHex ?? "";
    public bool NeedsWindowsProfile => Profile is null;
    public bool HasDistinctProfileName => Profile is not null && Profile.Name != Ssid;
    public string ProfileLabel => HasDistinctProfileName ? $"Profile · {Profile!.Name}" : "";
    public bool NeedsAccount => CanSaveAccount && !HasSavedAccount && !Connected;
    public string AccountStatus => HasSavedAccount ? "Account saved in Windows" :
        Profile is null ? "Set up this network in Windows first" :
        CanSaveAccount ? "Sign in with username and password" : Eap == "—" ? "Windows profile" : "Authentication managed by Windows / IT";

    // A scan advertises default algorithms. Windows decides which settings are usable for a named profile.
    private static bool Matches(WifiNetwork network, WifiProfile profile) =>
        network.SsidHex == profile.SsidHex && (network.ProfileName == profile.Name ||
            string.IsNullOrEmpty(network.ProfileName) && network.Security == profile.Security &&
            (profile.Cipher.Length == 0 || network.Cipher == profile.Cipher));

    public static IReadOnlyList<WifiCard> Create(WifiSnapshot snapshot, IReadOnlySet<string> saved)
    {
        var handled = new HashSet<WifiNetwork>();
        var cards = new List<WifiCard>();
        foreach (var profile in snapshot.Profiles)
        {
            var matches = snapshot.Networks.Where(network => Matches(network, profile))
                .OrderByDescending(network => network.ProfileName == profile.Name)
                .ThenByDescending(network => network.Connectable).ThenByDescending(network => network.Signal).ToArray();
            handled.UnionWith(matches);
            var network = matches.FirstOrDefault();
            bool connected = snapshot.ConnectedProfile == profile.Name;
            cards.Add(new(profile.Ssid, profile.Security, profile.Eap, profile,
                connected ? snapshot.Signal ?? network?.Signal : network?.Signal,
                connected ? "Connected" : network is { Connectable: true } ? "Available" : network is not null ? "Unavailable in Windows" :
                    snapshot.AvailabilityKnown ? "Not currently visible" : "Availability unknown",
                connected, !connected && (network?.Connectable == true || !snapshot.AvailabilityKnown), profile.CanSaveAccount && saved.Contains(profile.Name))
            {
                Address = connected ? snapshot.Ip.Addresses.FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)?.ToString() ?? "" : ""
            });
        }
        foreach (var group in snapshot.Networks.Where(network => !handled.Contains(network)).GroupBy(network => (network.SsidHex, network.Security)))
        {
            var network = group.MaxBy(item => item.Signal)!;
            cards.Add(new(string.IsNullOrEmpty(network.Ssid) ? "Hidden SSID" : network.Ssid, network.Security, "—", null,
                network.Signal, network.Connectable ? "Available" : "Unavailable in Windows", false, false, false)
                { SsidHex = network.SsidHex });
        }
        return cards.OrderByDescending(card => card.Connected).ThenByDescending(card => card.Signal).ThenBy(card => card.Ssid, StringComparer.CurrentCulture).ToArray();
    }
}

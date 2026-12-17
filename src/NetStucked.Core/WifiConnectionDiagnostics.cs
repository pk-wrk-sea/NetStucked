namespace NetStucked.Core;

public enum WifiStage { Request, Association, Authentication, Link, Ip, Gateway }
public enum WifiCheckpointState { Pending, Running, Passed, Failed, Unknown, Skipped }

public sealed record WifiCheckpoint(WifiStage Stage, WifiCheckpointState State, TimeSpan Elapsed, string Evidence);

public sealed record WifiConnectionResult(bool Connected, AdapterIpConfiguration Ip, string Summary);

public interface IWifiConnectionDiagnostics
{
    Task<WifiConnectionResult> ConnectWithTimelineAsync(Guid adapter, WifiProfile profile,
        IProgress<WifiCheckpoint> progress, CancellationToken token);
}

public sealed record WifiCard(string Ssid, string Security, string Eap, WifiProfile? Profile, int? Signal,
    string Availability, bool Connected, bool Connectable, bool HasSavedAccount)
{
    public bool CanSaveAccount => Profile is { PolicyManaged: false, Eap: "PEAP / MSCHAPv2" };
    public bool NeedsAccount => CanSaveAccount && !HasSavedAccount && !Connected;
    public string AccountStatus => HasSavedAccount ? "Account saved in Windows" :
        Profile is null ? "Set up a Windows profile to connect" :
        CanSaveAccount ? "No account saved by NetStucked" : Eap == "—" ? "Windows profile" : "Authentication managed by Windows / IT";

    public static IReadOnlyList<WifiCard> Create(WifiSnapshot snapshot, IReadOnlySet<string> saved)
    {
        var handled = new HashSet<WifiNetwork>();
        var cards = new List<WifiCard>();
        foreach (var profile in snapshot.Profiles)
        {
            var matches = snapshot.Networks.Where(network => network.SsidHex == profile.SsidHex &&
                (network.ProfileName == profile.Name || string.IsNullOrEmpty(network.ProfileName) && network.Security == profile.Security))
                .OrderByDescending(network => network.Connectable).ThenByDescending(network => network.Signal).ToArray();
            handled.UnionWith(matches);
            var network = matches.FirstOrDefault();
            bool connected = snapshot.ConnectedProfile == profile.Name;
            cards.Add(new(profile.Ssid, profile.Security, profile.Eap, profile,
                connected ? snapshot.Signal ?? network?.Signal : network?.Signal,
                connected ? "Connected" : network is { Connectable: true } ? "Available" : network is not null ? "Unavailable in Windows" :
                    snapshot.AvailabilityKnown ? "Not currently visible" : "Availability unknown",
                connected, !connected && (network?.Connectable == true || !snapshot.AvailabilityKnown), saved.Contains(profile.Name)));
        }
        foreach (var group in snapshot.Networks.Where(network => !handled.Contains(network)).GroupBy(network => (network.SsidHex, network.Security)))
        {
            var network = group.MaxBy(item => item.Signal)!;
            cards.Add(new(string.IsNullOrEmpty(network.Ssid) ? "Hidden SSID" : network.Ssid, network.Security, "—", null,
                network.Signal, network.Connectable ? "Available" : "Unavailable in Windows", false, false, false));
        }
        return cards.OrderByDescending(card => card.Connected).ThenByDescending(card => card.Signal).ThenBy(card => card.Ssid, StringComparer.CurrentCulture).ToArray();
    }
}

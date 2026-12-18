using CommunityToolkit.Mvvm.ComponentModel;
using NetStucked.Core;
using CommunityToolkit.Mvvm.Input;

namespace NetStucked.Desktop.ViewModels;

public sealed record WifiInfoField(string Name, string Value, string Status = "", string Extra = "")
{
    public string Text => string.Join(" · ", new[] { Value, Status, Extra }.Where(x => x.Length > 0));
}
public sealed record WifiDifference(string Name, string Selected, string Reference)
{
    public bool Changed => Selected != Reference;
}

public sealed class WifiInfoItem(WifiAttempt attempt, bool current = false)
{
    public WifiAttempt Attempt { get; } = attempt;
    public bool Current { get; } = current;
    public string Outcome => Attempt.Outcome switch
    {
        WifiOutcome.Connected => "Connected + IP",
        WifiOutcome.LinkOnly => "IP unconfirmed",
        WifiOutcome.Stopped => "Stopped",
        WifiOutcome.Failed => Attempt.Checkpoints.Any(c => c.Stage == WifiStage.Authentication &&
            c.State == WifiCheckpointState.Failed) ? "802.1X failed" : "Failed",
        _ => "Unconfirmed"
    };
    public string Time => Attempt.Started.ToLocalTime().ToString("dd MMM yyyy HH:mm:ss.fff");
    public override string ToString() => Current ? $"Current · {Time}" : $"{Time} · {Outcome} · {Attempt.Source}";
}

public sealed partial class WifiInfoViewModel : ObservableObject
{
    public bool Preview { get; }
    public WifiCard Card { get; }
    [ObservableProperty] private IReadOnlyList<WifiInfoField> _table = [];
    [ObservableProperty] private string _copyStatus = "";
    public string TableText => string.Join(Environment.NewLine, Table.Select(r => r.Name + "\t" + r.Text));
    public string TimelineText => string.Join(Environment.NewLine, Steps.Select(r =>
        $"{r.Title}\t{r.Status}\t{r.Elapsed}\t{r.Evidence}"));

    [RelayCommand]
    private void Copy(string? part)
    {
        string text = part switch
        {
            "table" => TableText,
            "timeline" => TimelineText,
            "all" => $"{Title}\n{Capture}\n{Summary}\n{TimelineText}\n{TableText}",
            "compare" => $"Field\t{Selected?.Time}\t{Baseline?.Time}\n" +
                string.Join(Environment.NewLine, Differences.Select(d => $"{d.Name}\t{d.Selected}\t{d.Reference}")),
            _ => Table.FirstOrDefault(r => r.Name == part)?.Text ?? ""
        };
        if (text.Length == 0) return;
        try { System.Windows.Clipboard.SetText(text); CopyStatus = "Copied"; }
        catch (System.Runtime.InteropServices.ExternalException) { CopyStatus = "Clipboard busy. Try again."; }
    }

    public string Title { get; }
    public string Profile { get; }
    public string ScanSummary { get; }
    public IReadOnlyList<WifiInfoItem> Attempts { get; }
    public bool HasData => Attempts.Count != 0;
    public bool CanCompare => Attempts.Count > 1;
    [ObservableProperty] private WifiInfoItem? _selected;
    [ObservableProperty] private WifiInfoItem? _baseline;
    [ObservableProperty] private IReadOnlyList<WifiInfoItem> _alternatives = [];
    [ObservableProperty] private IReadOnlyList<WifiInfoField> _address = [];
    [ObservableProperty] private IReadOnlyList<WifiInfoField> _dhcp = [];
    [ObservableProperty] private IReadOnlyList<WifiInfoField> _wireless = [];
    [ObservableProperty] private IReadOnlyList<WifiInfoField> _adapter = [];
    [ObservableProperty] private IReadOnlyList<WifiCheckpointRow> _steps = [];
    [ObservableProperty] private IReadOnlyList<WifiDifference> _differences = [];
    [ObservableProperty] private string _capture = "";
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private string _comparison = "";

    public WifiInfoViewModel(WifiAdapter adapter, WifiCard card, IReadOnlyList<WifiAttempt> history, WifiLinkInfo? current, WifiAttempt? completed = null, bool preview = false)
    {
        Preview = preview;
        Card = card;
        Title = "Connection Timeline · " + card.Ssid;
        Profile = adapter.Name + (card.Profile is null ? "" : " · " + card.Profile.Name);
        ScanSummary = $"{card.Security} · {card.Availability}" + (card.Signal is int signal ? $" · {signal}%" : "") +
            (card.Connected ? "\nCurrent adapter details could not be verified." : "\nNo recorded connection for this profile.") +
            " IP, gateway and DNS are unavailable.";
        var key = WifiNetworkKey.For(adapter.Id, card);
        var items = history.Where(a => a.Key == key).OrderByDescending(a => a.Started).Select(a => new WifiInfoItem(a)).ToList();
        if (completed?.Key == key)
        {
            items.RemoveAll(i => i.Attempt.Id == completed.Id);
            items.Insert(0, new(completed));
        }
        if (current is not null)
        {
            var now = DateTimeOffset.Now;
            items.Insert(0, new(new(Guid.Empty, key, now, now, "Windows",
                current.HasUsableAddress ? WifiOutcome.Connected : WifiOutcome.LinkOnly,
                current.HasUsableAddress ? "Connected · Adapter values at time of inspection." :
                    "Connected · No usable address observed.", card.Profile?.Cipher ?? "", card.Eap, current, []), true));
        }
        Attempts = items;
        Selected = items.FirstOrDefault();
    }

    partial void OnSelectedChanged(WifiInfoItem? value)
    {
        if (value is null) return;
        var item = value.Attempt;
        Capture = (value.Current ? "Current connection" : "Saved snapshot · " + item.Source) +
            $" · {item.Captured.ToLocalTime():dd MMM yyyy HH:mm:ss zzz}";
        CopyStatus = "";
        Summary = item.Summary;
        var d = item.Details;
        var m = item.Measurements;
        static string Value(string? text) => string.IsNullOrWhiteSpace(text) ? "—" : text;
        Table = [
            new("Connection-specific DNS Suffix", Value(d?.Suffix)), new("Description", Value(d?.Adapter)),
            new("Physical Address", Value(d?.ClientMac)), new("IPv4 Address", Value(d?.IPv4)),
            new("Subnet Mask", Value(d?.Mask)),
            new("Default Gateway", Value(d?.Gateway), "", m?.Gateway.ToString() ?? ""),
            new("DHCP Server", Value(d?.DhcpServer)), new("DNS Servers", Value(d?.Dns)),
            new("Public IP", Value(m?.PublicIp), m?.Status ?? "", m is null ? "" :
                $"Google  {m.Google}     ·     1.1.1.1  {m.Cloudflare}")
        ];
        Steps = item.Checkpoints.Select(c =>
        {
            var row = new WifiCheckpointRow(c.Stage, item.Measurements is null && c.Stage == WifiStage.Gateway && !c.Evidence.Contains("Ping"));
            row.Apply(c);
            return row;
        }).ToArray();
        (Address, Dhcp, Wireless, Adapter) = Fields(item);
        Alternatives = Attempts.Where(x => x != value).ToArray();
        Baseline = Alternatives.FirstOrDefault(x => !x.Current && x.Attempt.Started < item.Started &&
            x.Attempt.Outcome == WifiOutcome.Connected) ?? Alternatives.FirstOrDefault(x =>
                x.Attempt.Outcome == WifiOutcome.Connected) ?? Alternatives.FirstOrDefault();
        UpdateComparison();
    }

    partial void OnBaselineChanged(WifiInfoItem? value) => UpdateComparison();

    private void UpdateComparison()
    {
        if (Selected is null || Baseline is null || Baseline == Selected)
        {
            Differences = [];
            Comparison = "";
            return;
        }
        var selected = ComparisonFields(Selected);
        var baseline = ComparisonFields(Baseline);
        Differences = selected.Zip(baseline, (a,b) => new WifiDifference(a.Name, a.Value, b.Value)).ToArray();
        Comparison = $"{Differences.Count(row => row.Changed)} of {Differences.Count} fields differ";
    }

    private static IReadOnlyList<WifiInfoField> ComparisonFields(WifiInfoItem item)
    {
        var (address, dhcp, wireless, adapter) = Fields(item.Attempt);
        WifiInfoField Step(WifiStage stage)
        {
            var checkpoint = item.Attempt.Checkpoints.FirstOrDefault(c => c.Stage == stage);
            var row = new WifiCheckpointRow(stage);
            if (checkpoint is null) return new(row.Title, "—");
            row.Apply(checkpoint);
            var timing = checkpoint.ObservedDuration is { } duration ? $"{duration.TotalSeconds:0.00} s" : row.Elapsed;
            return new(row.Title, $"{row.Status} · {timing}");
        }
        var fields = wireless.Concat(address).Concat(dhcp).Concat(adapter)
            .Concat(Enum.GetValues<WifiStage>().Select(Step)).ToDictionary(f => f.Name);
        var result = new List<WifiInfoField> { new("Outcome", item.Outcome) };
        foreach (string name in new[] { "AP BSSID", "Signal quality", "Band / channel", "802.1X / EAP",
                     "IPv4 address", "Default gateway", "DHCP server", "DNS servers" })
            if (fields.Remove(name, out var field)) result.Add(field);
        var m = item.Attempt.Measurements;
        result.Add(new("Public IP", string.IsNullOrEmpty(m?.PublicIp) ? "—" : m.PublicIp));
        result.Add(new("Internet", m?.Status ?? "—"));
        result.Add(new("Gateway ping", m?.Gateway.ToString() ?? "—"));
        result.Add(new("Google ping", m is null ? "—" : $"{m.Google.Target} {m.Google}".Trim()));
        result.Add(new("1.1.1.1 ping", m?.Cloudflare.ToString() ?? "—"));
        result.AddRange(fields.Values);
        return result;
    }

    private static (WifiInfoField[], WifiInfoField[], WifiInfoField[], WifiInfoField[]) Fields(WifiAttempt attempt)
    {
        var d = attempt.Details;
        static WifiInfoField Field(string name, string? value) => new(name, string.IsNullOrWhiteSpace(value) ? "—" : value);
        static string? Time(DateTimeOffset? time) => time?.ToLocalTime().ToString("dd MMM yyyy HH:mm:ss zzz");
        return (
            [Field("IPv4 address", d?.IPv4), Field("Subnet mask", d?.Mask), Field("Default gateway", d?.Gateway),
                Field("Address source", d?.AddressSource), Field("IPv6 address", d?.IPv6), Field("Link-local IPv6", d?.LinkLocal)],
            [Field("DHCP enabled", d?.DhcpEnabled switch { true => "Yes", false => "No", _ => null }),
                Field("DHCP server", d?.DhcpServer), Field("Lease obtained", Time(d?.Obtained)), Field("Lease expires", Time(d?.Expires)),
                Field("DNS servers", d?.Dns), Field("DNS suffix", d?.Suffix)],
            [Field("AP BSSID", d?.Bssid), Field("Signal quality", d?.Signal is int signal ? signal + "%" : null),
                Field("Band / channel", d?.BandChannel), Field("Radio type", d?.Radio), Field("Rx / Tx link rate", d?.Rates)],
            [Field("Host name", d?.Host), Field("Adapter", d?.Adapter), Field("Interface", d?.Interface), Field("Client MAC", d?.ClientMac),
                Field("Security profile", attempt.Key.Security), Field("Profile cipher", attempt.Cipher), Field("802.1X method", attempt.Eap)]
        );
    }
}

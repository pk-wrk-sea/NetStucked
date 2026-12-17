using System.Text;
using System.Text.Json;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed record ColumnPreference(string Key, int Order, double Width, bool Visible, bool Stretch = false);
public sealed record PingTemplate(Guid Id, string Name, string Addresses);
public sealed record SavedWindowPlacement(string Monitor, double Left, double Top, double Width, double Height, bool Maximized);
public sealed class UserPreferences
{
    public int SchemaVersion { get; set; } = 1;
    public ProbeSettings Ping { get; set; } = new();
    public TraceSettings Trace { get; set; } = new();
    public string TargetText { get; set; } = "";
    public string TraceTarget { get; set; } = "";
    public Dictionary<string, List<ColumnPreference>> Columns { get; set; } = new();
    public Dictionary<string, string> TraceDescriptions { get; set; } = new();
    public List<PingTemplate> PingTemplates { get; set; } = [];
    public List<string> TraceHistory { get; set; } = [];
    public PortProbeSettings Port { get; set; } = new();
    public string PortTargetText { get; set; } = "";
    public List<PingTemplate> PortTemplates { get; set; } = [];
    public string Theme { get; set; } = "Light";
    public string CollectorUsername1 { get; set; } = "";
    public string CollectorUsername2 { get; set; } = "";
    public int UiZoomPercent { get; set; } = 100;
    public string TableDensity { get; set; } = "Comfortable";
    public string WindowPreset { get; set; } = "Auto · Fit work area";
    public SavedWindowPlacement? MainWindow { get; set; }
    public bool HideToTrayOnClose { get; set; } = true; // Existing schema-1 profiles used close-to-tray.
    public bool TrayHintShown { get; set; }
    public bool SidebarExpanded { get; set; } = true;
    public Dictionary<string, string> HopDescriptions { get; set; } = new();
    public bool WanDescriptions { get; set; } = true;
    public string PortNumbers { get; set; } = "443";
    public PortProtocol PortProtocol { get; set; }
    public bool PortMultipleTargets { get; set; }
    public bool PortContinuous { get; set; }
    public Dictionary<string, string> PortNumberTemplates { get; set; } = new();
    public Guid? WifiAdapter { get; set; }
    // No entry means all cards, including networks without a Windows profile.
    public Dictionary<Guid, HashSet<string>> VisibleWifiProfiles { get; set; } = new();
    public Dictionary<string, WifiProfileMetadata> WifiProfiles { get; set; } = new();
    public List<ServiceTestProfile> WifiTestProfiles { get; set; } = [];
    public List<WifiEvent> WifiHistory { get; set; } = [];
    public List<WifiTestRun> WifiTestRuns { get; set; } = [];
}

public sealed class UserSettingsStore
{
    private readonly SemaphoreSlim _saveGate = new(1, 1);
    public string DirectoryPath { get; }
    public UserPreferences Preferences { get; private set; } = new();
    public string? LoadError { get; private set; }
    public UserSettingsStore(string? directory = null)
    {
        DirectoryPath = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetStucked");
        try
        {
            string path = Path.Combine(DirectoryPath, "settings.json");
            if (!File.Exists(path))
            {
                Preferences.HideToTrayOnClose = false;
                return;
            }
            if (new FileInfo(path).Length > 2_000_000) throw new InvalidDataException("Settings file exceeds 2 MB.");
            var loaded = JsonSerializer.Deserialize<UserPreferences>(File.ReadAllText(path));
            if (loaded is null || loaded.SchemaVersion != 1 || loaded.Ping is null || loaded.Trace is null ||
                loaded.TargetText is null || loaded.TraceTarget is null || loaded.Columns is null || loaded.TraceDescriptions is null ||
                loaded.Columns.Any(pair => pair.Value is null || pair.Value.Any(column => column is null || string.IsNullOrEmpty(column.Key))) ||
                loaded.TraceDescriptions.Any(pair => pair.Value is null) || loaded.PingTemplates is null || loaded.TraceHistory is null ||
                loaded.PingTemplates.Count > 100 || loaded.PingTemplates.Any(t => t is null || t.Id == Guid.Empty || string.IsNullOrWhiteSpace(t.Name) || t.Name.Length > 80 || t.Addresses is null || t.Addresses.Length > 1000000) ||
                loaded.PingTemplates.Select(t => t.Id).Distinct().Count() != loaded.PingTemplates.Count ||
                loaded.PingTemplates.Select(t => t.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != loaded.PingTemplates.Count ||
                loaded.TraceHistory.Count > 100 || loaded.TraceHistory.Any(t => !TargetInputParser.IsValidHost(t)) ||
                loaded.Port is null || loaded.PortTargetText is null || loaded.PortTargetText.Length > 1000000 || loaded.PortTemplates is null ||
                loaded.PortTemplates.Count > 100 || loaded.PortTemplates.Any(t => t is null || t.Id == Guid.Empty || string.IsNullOrWhiteSpace(t.Name) || t.Name.Length > 80 || t.Addresses is null || t.Addresses.Length > 1000000) ||
                loaded.PortTemplates.Select(t => t.Id).Distinct().Count() != loaded.PortTemplates.Count ||
                loaded.PortTemplates.Select(t => t.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != loaded.PortTemplates.Count ||
                loaded.Theme is not ("Light" or "Dark" or "System") || loaded.HopDescriptions is null || loaded.HopDescriptions.Count > 1024 ||
                loaded.HopDescriptions.Any(p => !System.Net.IPAddress.TryParse(p.Key, out _) || p.Value is null || p.Value.Length > 512) ||
                loaded.PortNumbers is null || loaded.PortNumbers.Length > 2048 || !Enum.IsDefined(loaded.PortProtocol) ||
                loaded.PortNumberTemplates is null || loaded.PortNumberTemplates.Count > 100 || loaded.PortNumberTemplates.Any(p => p.Key.Length is < 1 or > 80 || p.Value is null || p.Value.Length > 2048))
                throw new InvalidDataException("Unsupported settings schema.");
            // Older files can have the former 100ms timeout. Preserve other user data while migrating the new lower bound.
            if (loaded.Ping.TimeoutMs is >= 100 and < 500) loaded.Ping = loaded.Ping with { TimeoutMs = 500 };
            if (loaded.Trace.TimeoutMs is >= 100 and < 500) loaded.Trace = loaded.Trace with { TimeoutMs = 500 };
            loaded.Ping.Validate(); loaded.Trace.Validate(); loaded.Port.Validate();
            if (loaded.WifiProfiles is null || loaded.WifiProfiles.Count > 1024 || loaded.WifiProfiles.Any(p => p.Key.Length > 512 || p.Value is null || p.Value.Description is null || p.Value.Description.Length > 512) ||
                loaded.WifiTestProfiles is null || loaded.WifiTestProfiles.Count > 100 || loaded.WifiTestProfiles.Any(p => p is null) || loaded.WifiTestProfiles.Select(p => p.Id).Distinct().Count() != loaded.WifiTestProfiles.Count ||
                loaded.WifiHistory is null || loaded.WifiHistory.Count > 500 || loaded.WifiHistory.Any(e => e is null || e.Adapter is null || e.Adapter.Length > 512 || e.Profile is null || e.Profile.Length > 512 || e.Event is null || e.Event.Length > 80 || e.Result is null || e.Result.Length > 80 || e.Message is null || e.Message.Length > 1024))
                throw new InvalidDataException("Invalid Wi-Fi preferences.");
            foreach (var profile in loaded.WifiTestProfiles) profile.Validate();
            loaded.VisibleWifiProfiles ??= new();
            foreach (var (adapter, names) in loaded.VisibleWifiProfiles.ToArray())
                if (adapter == Guid.Empty || names is null || names.Count is 0 or > 1024 ||
                    names.Any(name => string.IsNullOrEmpty(name) || name.Length > 256))
                    loaded.VisibleWifiProfiles.Remove(adapter);
            if (loaded.WifiTestRuns is null || loaded.WifiTestRuns.Count > 100 || loaded.WifiTestRuns.Any(r => r is null || r.Adapter is null || r.Adapter.Length > 512 || r.Ssid is null || r.Ssid.Length > 512 || r.Profile is null || r.Profile.Length > 512 || r.TestProfile is null || r.TestProfile.Length > 80 || r.Status is null || r.Results is null || r.Results.Count > 4 ||
                r.Results.Any(t => t is null || t.Service is null || t.Service.Length > 80 || t.Status is not ("PASS" or "FAIL" or "SKIPPED") || t.Message is null || t.Message.Length > 2048 || t.Target is null || t.Target.Length > 2048 || t.LatencyMs is { } ms && (!double.IsFinite(ms) || ms < 0))))
                throw new InvalidDataException("Invalid saved Wi-Fi test results.");
            if (loaded.CollectorUsername1 is null || loaded.CollectorUsername2 is null || new[] { loaded.CollectorUsername1, loaded.CollectorUsername2 }.Any(s => s.Length > 256 || s.Any(char.IsControl))) throw new InvalidDataException("Invalid saved Collector usernames.");
            if (loaded.UiZoomPercent is < 80 or > 150) loaded.UiZoomPercent = 100;
            if (loaded.TableDensity is not ("Compact" or "Comfortable")) loaded.TableDensity = "Comfortable";
            if (loaded.WindowPreset is not ("Auto · Fit work area" or "1024 × 768" or "1280 × 720" or "1366 × 768" or "1920 × 1080")) loaded.WindowPreset = "Auto · Fit work area";
            Preferences = loaded;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidDataException)
        {
            LoadError = $"Preferences were not loaded: {ex.Message}. Defaults are in use; original file is preserved until settings are saved.";
        }
    }

    public async Task SaveAsync(CancellationToken token = default)
    {
        string json = JsonSerializer.Serialize(Preferences, new JsonSerializerOptions { WriteIndented = true });
        if (Encoding.UTF8.GetByteCount(json) > 2_000_000) throw new InvalidDataException("Saved settings and templates exceed 2 MB.");
        await _saveGate.WaitAsync(token).ConfigureAwait(false);
        try { await SaveJsonAsync(json, token).ConfigureAwait(false); }
        finally { _saveGate.Release(); }
    }
    private async Task SaveJsonAsync(string json, CancellationToken token)
    {
        Directory.CreateDirectory(DirectoryPath);
        string path = Path.Combine(DirectoryPath, "settings.json");
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, json, Encoding.UTF8, token).ConfigureAwait(false);
            await AtomicFileReplace.MoveAsync(temporary, path, token).ConfigureAwait(false);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}

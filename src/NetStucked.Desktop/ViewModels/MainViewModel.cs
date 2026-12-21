using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Threading;

namespace NetStucked.Desktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public LivePingViewModel Ping { get; }
    public TracerouteWorkspaceViewModel TraceWorkspace { get; }
    public PortTestViewModel Port { get; }
    public UpdatesViewModel Updates { get; }
    public AppearanceViewModel Appearance { get; }
    public DnsResolverViewModel Dns { get; }
    public SubnetCalculatorViewModel Subnet { get; }
    public MacCheckerViewModel Mac { get; }
    private readonly Lazy<WifiProfilesViewModel> _wifi;
    private readonly Infrastructure.WifiHistory _wifiHistory;
    // Dormant legacy accessors support offline recovery/old regression fixtures only.
    // No production navigation, startup or timer dereferences these lazy workflows.
    private readonly Lazy<UrlCheckerViewModel> _url;
    private readonly Lazy<MonitoringViewModel> _monitoring;
    private readonly Lazy<Services.EngineeringContext> _engineering;
    private readonly Lazy<DashboardViewModel> _dashboard;
    private readonly Lazy<InventoryViewModel> _inventory;
    private readonly Lazy<TopologyViewModel> _topology;
    private readonly Lazy<AdvisoryPlannerViewModel> _planner;
    public UrlCheckerViewModel Url => _url.Value;
    public MonitoringViewModel Monitoring => _monitoring.Value;
    private readonly Lazy<ConfigCollectorViewModel> _collector;
    public ConfigCollectorViewModel Collector => _collector.Value;
    public Services.EngineeringContext Engineering => _engineering.Value;
    public DashboardViewModel Dashboard => _dashboard.Value;
    public InventoryViewModel Inventory => _inventory.Value;
    public TopologyViewModel Topology => _topology.Value;
    public AdvisoryPlannerViewModel Planner => _planner.Value;
    private readonly Lazy<IpsCoverageViewModel> _coverage;
    public IpsCoverageViewModel Coverage => _coverage.Value;
    [ObservableProperty] private bool _sidebarExpanded = true;
    private bool _narrowNavigation;
    private bool _navigationOverlay;
    private bool _windowPresentationActive = true;
    public bool ShowNavigationLabels => _narrowNavigation ? _navigationOverlay : SidebarExpanded;
    public double NavigationWidth => _narrowNavigation || !SidebarExpanded ? 64 : 220;
    public double NavigationPanelWidth => ShowNavigationLabels ? 220 : 64;

    public void SetWindowPresentationActive(bool active)
    {
        if (_windowPresentationActive == active) return;
        _windowPresentationActive = active;
        UpdatePresentation();
    }

    private void UpdatePresentation()
    {
        Ping.SetPresentationActive(_windowPresentationActive && ReferenceEquals(CurrentPage, Ping));
        TraceWorkspace.SetPresentationActive(_windowPresentationActive && ReferenceEquals(CurrentPage, TraceWorkspace));
        Port.SetPresentationActive(_windowPresentationActive && ReferenceEquals(CurrentPage, Port));
    }

    public void SetNavigationWidth(double clientWidth)
    {
        bool narrow = clientWidth < 1008;
        if (_narrowNavigation == narrow) return;
        _narrowNavigation = narrow;
        _navigationOverlay = false;
        NotifyNavigationLayout();
    }

    [RelayCommand] private void ToggleSidebar()
    {
        if (!_narrowNavigation) { SidebarExpanded = !SidebarExpanded; return; }
        _navigationOverlay = !_navigationOverlay;
        NotifyNavigationLayout();
    }
    partial void OnSidebarExpandedChanged(bool value)
    {
        Ping.Store.Preferences.SidebarExpanded = value;
        NotifyNavigationLayout();
    }
    private void NotifyNavigationLayout()
    {
        OnPropertyChanged(nameof(ShowNavigationLabels));
        OnPropertyChanged(nameof(NavigationWidth));
        OnPropertyChanged(nameof(NavigationPanelWidth));
    }
    public TracerouteViewModel Trace => TraceWorkspace.SelectedSession;
    private readonly DispatcherTimer _activity;
    public bool IsPingActive => Ping.IsActive;
    public bool IsTraceActive => TraceWorkspace.IsActive;
    public bool IsPortActive => Port.IsActive;
    [ObservableProperty] private object _currentPage;
    [ObservableProperty] private string _pageTitle = "Live Ping";
    [ObservableProperty] private string _pageSubtitle = "Ping multiple hosts or subnets and monitor response in real time";
    [ObservableProperty] private string _selectedPage = "Live Ping";
    private readonly Lazy<RemoteDiagnosticsViewModel> _remote;
    public bool HasRemoteJobs => _remote.IsValueCreated && _remote.Value.HasJobs;
    private Task StopRemote(bool shutdown) => _remote.IsValueCreated ? _remote.Value.StopAsync(shutdown) : Task.CompletedTask;
    public CaptureViewModel Capture { get; } = new();
    public OperationsDashboardViewModel Operations { get; }
    public string Version => Updates.CurrentVersion;
    public MainViewModel(LivePingViewModel ping, TracerouteWorkspaceViewModel trace, PortTestViewModel port, UpdatesViewModel updates, AppearanceViewModel appearance, DnsResolverViewModel dns, SubnetCalculatorViewModel subnet, MacCheckerViewModel mac, Lazy<UrlCheckerViewModel> url, Lazy<MonitoringViewModel> monitoring, Lazy<ConfigCollectorViewModel> collector, Lazy<Services.EngineeringContext> engineering, Lazy<DashboardViewModel> dashboard, Lazy<InventoryViewModel> inventory, Lazy<TopologyViewModel> topology, Lazy<AdvisoryPlannerViewModel> planner, Lazy<IpsCoverageViewModel> coverage, Lazy<WifiProfilesViewModel> wifi, Infrastructure.WifiHistory wifiHistory, Lazy<RemoteDiagnosticsViewModel> remote)
    {
        Ping = ping; TraceWorkspace = trace; Port = port; Updates = updates; Appearance = appearance; _currentPage = ping; _sidebarExpanded = ping.Store.Preferences.SidebarExpanded;
        Dns = dns; Subnet = subnet; Mac = mac; _url = url; _monitoring = monitoring; _collector = collector;
        _wifi = wifi;
        _remote = remote;
        _wifiHistory = wifiHistory;
        _engineering = engineering; _dashboard = dashboard; _inventory = inventory; _topology = topology; _planner = planner; _coverage = coverage;
        Operations = new(this);
        Updates.StopDiagnosticsAsync = PrepareForUpdateAsync;
        Ping.SetPresentationActive(true); TraceWorkspace.SetPresentationActive(false);
        Ping.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Ping.IsActive)) OnPropertyChanged(nameof(IsPingActive)); };
        TraceWorkspace.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(TraceWorkspace.IsActive)) OnPropertyChanged(nameof(IsTraceActive)); };
        Port.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Port.IsActive)) OnPropertyChanged(nameof(IsPortActive)); };
        _activity = new DispatcherTimer(TimeSpan.FromMilliseconds(150), DispatcherPriority.Background, (_, _) => { Ping.UpdateState(); TraceWorkspace.UpdateStates(); Port.UpdateState(); if (HasRemoteJobs) _remote.Value.Tick(); if (_windowPresentationActive && SelectedPage == "Dashboard") Operations.Refresh(); }, Dispatcher.CurrentDispatcher);
        _activity.Start();
    }
    [RelayCommand]
    private void Navigate(string page)
    {
        if (_navigationOverlay) ToggleSidebar();
        if (SelectedPage == page || page is "Monitoring" or "Topology Explorer" or "Inventory" or "URL Checker" or "CVE & Upgrade Planner" or "Config Collector" or "CVE Checker | IPS") return;
        SelectedPage = page; PageTitle = page == "Updates" ? "Updates & Recovery" : page;
        CurrentPage = page switch
        {
            "Live Ping" => Ping,
            "Traceroute" => TraceWorkspace,
            "Port Test" => Port,
            "DNS Resolver" => Dns,
            "Subnet Calculator" => Subnet,
            "MAC Checker" => Mac,
            "Multi-Point Capture" => Capture,
            "Remote Diagnostics" => _remote.Value,
            "Wi-Fi Diagnostics" => _wifi.Value,
            "Updates" => Updates,
            "Settings" => Appearance,
            "Dashboard" => Operations,
            _ => new PlaceholderViewModel("Pending - Coming Soon")
        };
        PageSubtitle = page switch { "Live Ping" => "Ping multiple hosts or subnets and monitor response in real time", "Traceroute" => "Trace route hops and monitor path response in real time", "Port Test" => "Test TCP ports across hosts and subnets", "DNS Resolver" => "Look up selected DNS records through system or custom resolvers", "Subnet Calculator" => "Calculate IPv4 subnet ranges as you type", "MAC Checker" => "Look up registered vendors through MACVendors.com", "Updates" => "Manage application versions", "Settings" => "Appearance and application preferences", _ => "" };
        UpdatePresentation();
        if (page == "Config Collector") PageSubtitle = "Import devices, verify Data / Ping / Auth, then collect read-only Cisco configurations";
        if (page == "Dashboard") { PageSubtitle = "Current diagnostics and observed results"; Operations.Refresh(true); }
        if (page == "Remote Diagnostics") PageSubtitle = "Cisco devices and persistent SSH sessions";
        if (page == "Wi-Fi Diagnostics") { PageSubtitle = "Windows Wi-Fi profiles and connection checkpoints"; _wifi.Value.Activate(); }
        if (page == "CVE Checker | IPS") PageSubtitle = "Import VA reports and compare IPS signature coverage from Palo Alto and Check Point sources";
    }
    public async Task ShutdownAsync() { _activity.Stop(); await Task.WhenAll(Ping.DisposeAsync().AsTask(), TraceWorkspace.DisposeAsync().AsTask(), Port.DisposeAsync().AsTask(), Updates.DisposeAsync().AsTask(), Dns.DisposeAsync().AsTask(), Mac.DisposeAsync().AsTask(), StopRemote(true), StopWifiAsync(), _wifiHistory.StopAsync(), StopLegacyAsync()); await Ping.Store.SaveAsync(); }
    private Task StopWifiAsync() => _wifi.IsValueCreated ? _wifi.Value.StopAsync() : Task.CompletedTask;
    private async Task StopLegacyAsync()
    {
        if (_collector.IsValueCreated) await _collector.Value.StopForUpdateAsync();
        if (_coverage.IsValueCreated) await _coverage.Value.StopForUpdateAsync();
        if (_url.IsValueCreated) await _url.Value.StopForUpdateAsync();
        if (_monitoring.IsValueCreated) await _monitoring.Value.StopForUpdateAsync();
        if (_engineering.IsValueCreated) await _engineering.Value.StopAsync();
    }
    public async Task PrepareForUpdateAsync()
    {
        if (TraceWorkspace.RemoveSessionCommand.ExecutionTask is { } closing) await closing;
        await Task.WhenAll(Ping.StopForUpdateAsync(), Port.StopForUpdateAsync(), Task.WhenAll(TraceWorkspace.Sessions.ToArray().Select(s => s.StopForUpdateAsync())));
        await TraceWorkspace.StopMetadataAsync();
        await Task.WhenAll(Dns.StopForUpdateAsync(), Mac.StopForUpdateAsync(), StopRemote(false), StopWifiAsync(), StopLegacyAsync());
        Ping.Store.Preferences.TraceTarget = Trace.Target;
        await Ping.Store.SaveAsync();
    }
}

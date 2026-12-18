using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed partial class WindowsWifiService : IWifiInfoSource
{
    public IDisposable Subscribe(Action<WifiLinkEvent> receive) => new Subscription(receive);

    private sealed class Subscription : IDisposable
    {
        private readonly WlanHandle _handle = Open();
        private readonly NotificationCallback _callback;
        public Subscription(Action<WifiLinkEvent> receive)
        {
            _callback = (ref Notification evt, IntPtr _) =>
            {
                // WLAN_CONNECTION_NOTIFICATION_DATA belongs to Windows only during this callback.
                if (evt.Source != 8 || evt.Code is not (10 or 21) || evt.Data == IntPtr.Zero || evt.Size < 564) return;
                var ssid = Marshal.PtrToStructure<Ssid>(evt.Data + 516);
                if (ssid.Length > 32) return;
                var name = Marshal.PtrToStringUni(evt.Data + 4, 256)?.TrimEnd('\0') ?? "";
                receive(new(evt.Adapter, name, SsidHex(ssid), DateTimeOffset.Now,
                    unchecked((uint)Marshal.ReadInt32(evt.Data, 560)), evt.Code == 21));
            };
            try { Check(Native.WlanRegisterNotification(_handle.Handle, 8, false, _callback, IntPtr.Zero, IntPtr.Zero, out _)); }
            catch { _handle.Dispose(); throw; }
        }

        public void Dispose()
        {
            Native.WlanRegisterNotification(_handle.Handle, 0, false, null, IntPtr.Zero, IntPtr.Zero, out _);
            _handle.Dispose();
            GC.KeepAlive(_callback);
        }
    }

    public Task<WifiLinkInfo?> GetDetailsAsync(WifiNetworkKey key, CancellationToken token) =>
        Task.Run(() => OperatingSystem.IsWindows() ? ReadDetails(key, token) : null, token);

    private static Association? VerifiedLink(IntPtr handle, WifiNetworkKey key)
    {
        var id = key.Adapter;
        if (Native.WlanQueryInterface(handle, ref id, 7, IntPtr.Zero, out var size, out var ptr, out _) != 0) return null;
        try
        {
            if (size < Marshal.SizeOf<ConnectionAttributes>()) return null;
            var link = Marshal.PtrToStructure<ConnectionAttributes>(ptr);
            return link.State == 1 && link.Profile == key.Profile && SsidHex(link.Association.Ssid) == key.SsidHex
                ? link.Association : null;
        }
        finally { Native.WlanFreeMemory(ptr); }
    }

    [SupportedOSPlatform("windows")]
    private static WifiLinkInfo? ReadDetails(WifiNetworkKey key, CancellationToken token)
    {
        using var handle = Open();
        if (VerifiedLink(handle.Handle, key) is not { } link) return null;
        var adapter = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n =>
            Guid.TryParse(n.Id, out var id) && id == key.Adapter);
        if (adapter is null) return null;
        token.ThrowIfCancellationRequested();
        var props = adapter.GetIPProperties();
        var v4 = adapter.Supports(NetworkInterfaceComponent.IPv4) ? props.GetIPv4Properties() : null;
        var addresses = props.UnicastAddresses.Where(a =>
            a.DuplicateAddressDetectionState is DuplicateAddressDetectionState.Preferred or DuplicateAddressDetectionState.Deprecated &&
            !IPAddress.IsLoopback(a.Address)).Take(32).ToArray();
        var ipv4 = addresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork).ToArray();
        var ipv6 = addresses.Where(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6).ToArray();
        var lease = v4?.IsDhcpEnabled == true && ipv4.Any(a => a.PrefixOrigin == PrefixOrigin.Dhcp)
            ? ReadLease(v4.Index, ipv4) : default;
        static string Join(IEnumerable<object> items) => string.Join(", ", items.Take(32));
        static string Address(UnicastIPAddressInformation a) => $"{a.Address}/{a.PrefixLength}";
        var mac = adapter.GetPhysicalAddress().GetAddressBytes();
        var data = new WifiLinkInfo
        {
            Host = Environment.MachineName, Adapter = adapter.Description,
            Interface = v4 is null ? adapter.Name : $"{adapter.Name} · ifIndex {v4.Index}",
            ClientMac = Mac(mac), Bssid = Mac(link.Bssid), Signal = link.Signal <= 100 ? (int)link.Signal : null,
            BandChannel = BandChannel(handle.Handle, key.Adapter, link),
            Radio = link.Phy switch { 4 => "802.11a", 5 => "802.11b", 6 => "802.11g", 7 => "802.11n",
                8 => "802.11ac", 9 => "802.11ad", 10 => "802.11ax", 11 => "802.11be", _ => "" },
            Rates = link.RxRate == 0 || link.TxRate == 0 ? "" : $"{link.RxRate / 1000d:0.##} / {link.TxRate / 1000d:0.##} Mbps",
            IPv4 = Join(ipv4.Select(a => a.Address)), Mask = Join(ipv4.Select(a => $"{a.IPv4Mask} (/{a.PrefixLength})")),
            IPv6 = Join(ipv6.Where(a => !a.Address.IsIPv6LinkLocal).Select(Address)),
            LinkLocal = Join(ipv6.Where(a => a.Address.IsIPv6LinkLocal).Select(Address)),
            AddressSource = Join(ipv4.Select(a => IsLocal(a.Address) ? "Link-local (APIPA)" :
                a.PrefixOrigin == PrefixOrigin.Dhcp ? "DHCP" : a.PrefixOrigin.ToString()).Distinct()),
            Gateway = Join(props.GatewayAddresses.Select(g => g.Address)), DhcpEnabled = v4?.IsDhcpEnabled,
            DhcpServer = Join(props.DhcpServerAddresses.Where(ip => !ip.Equals(IPAddress.Any))),
            Obtained = lease.Start, Expires = lease.End, Dns = Join(props.DnsAddresses), Suffix = props.DnsSuffix,
            HasUsableAddress = addresses.Any(a => !IsLocal(a.Address) && !a.Address.IsIPv6LinkLocal &&
                !a.Address.Equals(IPAddress.Any) && !a.Address.Equals(IPAddress.IPv6Any))
        };
        token.ThrowIfCancellationRequested();
        // Never mix two adapter states if a roam or network switch occurred mid-read.
        return VerifiedLink(handle.Handle, key) is { } after && after.Bssid.SequenceEqual(link.Bssid) ? data : null;
    }

    private static bool IsLocal(IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetwork && address.GetAddressBytes() is [169, 254, _, _];

    private static string Mac(byte[] bytes) => bytes.Any(b => b != 0) ? BitConverter.ToString(bytes).Replace('-', ':') : "";

    private static string BandChannel(IntPtr handle, Guid adapter, Association link)
    {
        if (Native.WlanQueryInterface(handle, ref adapter, 8, IntPtr.Zero, out var size, out var value, out _) != 0) return "";
        int number;
        try { number = size >= 4 ? Marshal.ReadInt32(value) : 0; }
        finally { Native.WlanFreeMemory(value); }
        if (number <= 0) return "";
        string channel = $"Ch {number}";
        // Channel numbers overlap across bands. Use the associated BSSID's measured center frequency.
        if (WlanGetNetworkBssList(handle, ref adapter, IntPtr.Zero, 3, false, IntPtr.Zero, out var list) != 0) return channel;
        try
        {
            int total = Marshal.ReadInt32(list), count = Marshal.ReadInt32(list, 4);
            int stride = Marshal.SizeOf<BssEntry>();
            if (total < 8 || count > (total - 8) / stride || count > 4096) return channel;
            for (int i = 0; i < count; i++)
            {
                var entry = Marshal.PtrToStructure<BssEntry>(list + 8 + i * stride);
                if (!entry.Bssid.SequenceEqual(link.Bssid) || SsidHex(entry.Ssid) != SsidHex(link.Ssid)) continue;
                return entry.Khz switch
                {
                    >= 2400000 and < 2500000 => "2.4 GHz · " + channel,
                    >= 4900000 and < 5925000 => "5 GHz · " + channel,
                    >= 5925000 and <= 7125000 => "6 GHz · " + channel,
                    _ => channel
                };
            }
            return channel;
        }
        finally { Native.WlanFreeMemory(list); }
    }

    // Fixed WLAN_BSS_ENTRY header including WLAN_RATE_SET (126 USHORTs) and IE offsets.
    [StructLayout(LayoutKind.Sequential, Size = 360)]
    private struct BssEntry
    {
        public Ssid Ssid;
        public uint PhyId;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)] public byte[] Bssid;
        public uint Type, Phy;
        public int Rssi;
        public uint Quality;
        public byte Regulatory;
        public ushort Beacon;
        public ulong Timestamp, HostTimestamp;
        public ushort Capability;
        public uint Khz;
    }

    [DllImport("wlanapi.dll")]
    private static extern uint WlanGetNetworkBssList(IntPtr handle, ref Guid adapter, IntPtr ssid, uint type,
        [MarshalAs(UnmanagedType.Bool)] bool security, IntPtr reserved, out IntPtr list);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AddressString
    {
        public IntPtr Next;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)] public string Ip;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 16)] public string Mask;
        public uint Context;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    private struct AdapterInfo
    {
        public IntPtr Next;
        public uint Combo;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 132)] public string Description;
        public uint Length;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public byte[] Address;
        public uint Index, Type, Dhcp;
        public IntPtr Current;
        public AddressString Ip, Gateway, Server;
        public int Wins;
        public AddressString Primary, Secondary;
        public long Obtained, Expires;
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetAdaptersInfo(IntPtr buffer, ref uint bytes);

    private static (DateTimeOffset? Start, DateTimeOffset? End) ReadLease(int index, UnicastIPAddressInformation[] addresses)
    {
        uint bytes = 0;
        if (!Environment.Is64BitProcess || GetAdaptersInfo(IntPtr.Zero, ref bytes) != 111 || bytes is 0 or > 4194304) return default;
        var buffer = Marshal.AllocHGlobal((int)bytes);
        try
        {
            if (GetAdaptersInfo(buffer, ref bytes) != 0) return default;
            var entry = buffer;
            for (int i = 0; i < 1024 && entry != IntPtr.Zero; i++)
            {
                var info = Marshal.PtrToStructure<AdapterInfo>(entry);
                if (info.Index == index && info.Dhcp != 0 && addresses.Any(a => a.Address.ToString() == info.Ip.Ip) &&
                    info.Obtained > 0 && info.Expires > info.Obtained && info.Expires <= 253402300799)
                    return (DateTimeOffset.FromUnixTimeSeconds(info.Obtained), DateTimeOffset.FromUnixTimeSeconds(info.Expires));
                entry = info.Next;
            }
            return default;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }
}

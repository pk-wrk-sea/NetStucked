using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

internal static class WifiLatency
{
    private static bool Expected(Exception e) => e is Win32Exception or IOException or HttpRequestException
        or SocketException or InvalidOperationException or NotSupportedException or OperationCanceledException;

    // A single fixed HTTPS destination, no redirects, credentials, cookies or global DNS fallback.
    private static async Task<string> PublicAddressAsync(AdapterIpConfiguration ip, CancellationToken token)
    {
        try
        {
            using var handler = new SocketsHttpHandler
            {
                UseCookies = false, UseProxy = false, AllowAutoRedirect = false,
                ConnectCallback = async (context, ct) =>
                {
                    var addresses = await WifiServiceTests.ResolveAsync(context.DnsEndPoint.Host, ip, ct);
                    return new NetworkStream(await WifiServiceTests.ConnectSocketAsync(
                        addresses.Where(IsExternal).ToArray(), 443, ip, ct), ownsSocket: true);
                }
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(4), MaxResponseContentBufferSize = 80 };
            var body = (await client.GetStringAsync("https://api.ipify.org/", token)).Trim();
            if (IPAddress.TryParse(body, out var address) && IsExternal(address) && address.ToString() == body)
                return body;
        }
        catch (Exception e) when (Expected(e)) { token.ThrowIfCancellationRequested(); }
        return "";
    }

    internal static bool IsExternal(IPAddress address)
    {
        var b = address.GetAddressBytes();
        if (b.Length == 16) return (b[0] & 224) == 32 && !(b[0] == 32 && b[1] == 1 && b[2] == 13 && b[3] == 184);
        return b[0] is not (0 or 10 or 127 or >= 224) &&
            !(b[0] == 100 && b[1] is >= 64 and < 128) && !(b[0] == 169 && b[1] == 254) &&
            !(b[0] == 172 && b[1] is >= 16 and < 32) && !(b[0] == 192 && b[1] is 168 or 0) &&
            !(b[0] == 198 && (b[1] is 18 or 19 || b[1] == 51 && b[2] == 100)) &&
            !(b[0] == 203 && b[1] == 0 && b[2] == 113);
    }

    public static Task<WifiMeasurements?> CheckAsync(AdapterIpConfiguration ip, Func<bool> stable, Action<int> progress,
        CancellationToken token) => RunAsync(ip, stable, progress,
            ct => WifiServiceTests.ResolveAsync("google.com", ip, ct),
            ct => PublicAddressAsync(ip, ct), WifiServiceTests.SourcePingAsync, token);

    internal static async Task<WifiMeasurements?> RunAsync(AdapterIpConfiguration ip, Func<bool> stable, Action<int> progress,
        Func<CancellationToken, Task<IReadOnlyList<IPAddress>>> resolve, Func<CancellationToken, Task<string>> lookup,
        Func<IPAddress, IPAddress, int, CancellationToken, Task<double>> ping, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!stable()) return null;
        using var scope = CancellationTokenSource.CreateLinkedTokenSource(token);
        var publicIp = lookup(scope.Token);
        try
        {
            IPAddress? google = null;
            using (var dns = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                dns.CancelAfter(1500);
                try { google = (await resolve(dns.Token)).FirstOrDefault(IsExternal); }
                catch (Exception e) when (Expected(e)) { token.ThrowIfCancellationRequested(); }
            }
            var gateway = ip.Gateways.FirstOrDefault(g => g.AddressFamily == AddressFamily.InterNetwork) ?? ip.Gateways.FirstOrDefault();
            IPAddress?[] targets = [gateway, google, IPAddress.Parse("1.1.1.1")];
            int[] attempts = new int[3];
            var replies = targets.Select(_ => new List<double>(5)).ToArray();
            var clock = Stopwatch.StartNew();
            for (int i = 0; i < 5; i++)
            {
                token.ThrowIfCancellationRequested();
                if (!stable()) return null;
                progress(i + 1);
                token.ThrowIfCancellationRequested();
                long until = (i + 1) * 1000L;
                int budget = (int)Math.Min(850, until - clock.ElapsedMilliseconds);
                if (budget > 0) await Task.WhenAll(Enumerable.Range(0, 3).Select(n => Sample(n, budget)));
                var wait = until - clock.ElapsedMilliseconds;
                if (wait > 0) await Task.Delay((int)wait, token);
            }
            var address = await publicIp;
            token.ThrowIfCancellationRequested();
            return stable() ? new(address, Result(0), Result(1), Result(2)) : null;

            WifiEcho Result(int n) => new(targets[n]?.ToString() ?? "", attempts[n], replies[n].Count,
                replies[n].Count == 0 ? null : replies[n].Average());

            async Task Sample(int n, int timeout)
            {
                if (targets[n] is not { } target) return;
                try
                {
                    var source = WifiServiceTests.Source(ip, target.AddressFamily);
                    if (source.IsIPv6LinkLocal && !target.IsIPv6LinkLocal) return;
                    var ms = await ping(source, target, timeout, token);
                    attempts[n]++;
                    replies[n].Add(ms);
                }
                catch (Win32Exception e) when (e.NativeErrorCode == 11010) { attempts[n]++; }
                catch (IOException) { attempts[n]++; }
                catch (Exception e) when (Expected(e)) { token.ThrowIfCancellationRequested(); }
            }
        }
        finally
        {
            scope.Cancel();
            try { await publicIp; }
            catch (OperationCanceledException) when (scope.IsCancellationRequested) { }
        }
    }
}

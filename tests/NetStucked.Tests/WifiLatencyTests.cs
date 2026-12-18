using System.Net;
using NetStucked.Core;
using NetStucked.Infrastructure;
using Xunit;

namespace NetStucked.Tests;

public sealed class WifiLatencyTests
{
    private static readonly IPAddress Local = IPAddress.Parse("192.0.2.5");
    private static readonly IPAddress Router = IPAddress.Parse("192.0.2.1");
    private static readonly IPAddress Google = IPAddress.Parse("8.8.8.8");
    private static readonly AdapterIpConfiguration Link = new(8, 0, [Local], [Router], []);

    [Fact]
    public async Task FiveParallelRoundsUseSelectedSourceAndAverageOnlyEchoes()
    {
        var calls = new List<IPAddress>();
        var rounds = new List<int>();
        Task<double> Echo(IPAddress source, IPAddress destination, int timeout, CancellationToken ct)
        {
            Assert.Equal(Local, source);
            Assert.InRange(timeout, 1, 850);
            calls.Add(destination);
            if (destination.Equals(Router) && rounds.Count % 2 == 0) throw new IOException();
            return Task.FromResult<double>(rounds.Count);
        }
        var data = await WifiLatency.RunAsync(Link, () => true, rounds.Add,
            _ => Task.FromResult<IReadOnlyList<IPAddress>>([IPAddress.Loopback, Google]),
            _ => Task.FromResult("203.0.113.7"), Echo, default);
        Assert.NotNull(data);
        Assert.Equal([1, 2, 3, 4, 5], rounds);
        Assert.Equal(15, calls.Count);
        Assert.Equal(new WifiEcho(Router.ToString(), 5, 3, 3), data.Gateway);
        Assert.Equal(new WifiEcho(Google.ToString(), 5, 5, 3), data.Google);
        Assert.Equal(new WifiEcho("1.1.1.1", 5, 5, 3), data.Cloudflare);
        Assert.Equal("Internet connected", data.Status);
    }

    [Fact]
    public async Task MissingGatewayAndDnsStaySeparateFromIcmpTimeouts()
    {
        var data = await WifiLatency.RunAsync(Link with { Gateways = [] }, () => true, _ => { },
            _ => throw new IOException(), _ => Task.FromResult(""),
            (_, destination, _, _) =>
            {
                Assert.Equal("1.1.1.1", destination.ToString());
                throw new System.ComponentModel.Win32Exception(11010);
            }, default);
        Assert.NotNull(data);
        Assert.Equal(0, data.Google.Attempts);
        Assert.Equal(0, data.Gateway.Attempts);
        Assert.Equal(5, data.Cloudflare.Attempts);
        Assert.Null(data.Cloudflare.AverageMs);
        Assert.Equal("Internet unconfirmed", data.Status);
    }

    [Fact]
    public async Task PathChangeDiscardsResultsAndDrainsLookup()
    {
        int reads = 0;
        bool drained = false;
        var result = await WifiLatency.RunAsync(Link, () => ++reads < 2, _ => throw new Exception(),
            _ => Task.FromResult<IReadOnlyList<IPAddress>>([Google]),
            async ct =>
            {
                try { await Task.Delay(Timeout.Infinite, ct); return ""; }
                finally { drained = true; }
            }, (_, _, _, _) => throw new Exception(), default);
        Assert.Null(result);
        Assert.True(drained);
    }

    [Fact]
    public async Task CancellationStopsFurtherRounds()
    {
        using var stop = new CancellationTokenSource();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WifiLatency.RunAsync(Link, () => true,
            round => { Assert.Equal(1, round); stop.Cancel(); },
            _ => Task.FromResult<IReadOnlyList<IPAddress>>([Google]), _ => Task.FromResult(""),
            (_, _, _, ct) => Task.FromCanceled<double>(ct), stop.Token));
    }

    [Theory]
    [InlineData("WPA2-Personal")]
    [InlineData("WPA3-Personal")]
    public void PasswordChangePreservesProfileAndScope(string security)
    {
        var xml = WifiProfileXml.Personal(new("lab-profile", "LAB", security, false, "", "sample-old"));
        var original = WifiProfileXml.Describe(xml, 0, 1);
        Assert.True(original.Personal && original.CanEdit && !original.PerUser);
        Assert.False(WifiProfileXml.Describe(xml, 1, 1).CanEdit);
        var update = WifiProfileXml.ReplacePersonalKey(xml, "sample-new");
        Assert.Equal(WifiProfileXml.ExportSafe(xml), WifiProfileXml.ExportSafe(update));
        Assert.DoesNotContain("sample-old", update);
        Assert.Contains("sample-new", update);
        Assert.Throws<ArgumentException>(() => WifiProfileXml.ReplacePersonalKey(xml, "short"));
    }
}

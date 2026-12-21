using NetStucked.Core;
using Xunit;

namespace NetStucked.Tests;

public class RemoteDiagnosticsTests
{
    private static RemoteProfile Profile => new(Guid.NewGuid(), "BR1", "192.0.2.1", 22, CiscoPlatform.IOSXE, "test");
    private const string Destination = "203.0.113.8";
    [Theory]
    [InlineData("203.0.113.8\nreload")]
    [InlineData("192.0.2.1 | include x")]
    [InlineData("1")]
    [InlineData("224.0.0.1")]
    [InlineData("0.0.0.0")]
    [InlineData("192.0.2.0/24")]
    public void RejectScopeOrControl(string input) =>
        Assert.Throws<ArgumentException>(() => RemoteCli.Command(Profile, input, true));

    [Theory]
    [InlineData("Vlan100\r", "default")]
    [InlineData("source ip", "default")]
    [InlineData("", "A|b")]
    [InlineData("", "X;show")]
    public void OnlySingleTokens(string source, string vrf) =>
        Assert.Throws<ArgumentException>(() => RemoteCli.Command(Profile with { Source = source, Vrf = vrf }, Destination, false));

    [Fact]
    public void OnlyTemplateCommands()
    {
        var p = Profile with { Source = "Vlan100", Vrf = "CORP" };
        Assert.Equal("traceroute vrf CORP 203.0.113.8 source Vlan100 numeric timeout 1 probe 1", RemoteCli.Command(p, Destination, true));
        Assert.Equal("ping vrf CORP 203.0.113.8 source Vlan100 repeat 1 timeout 1", RemoteCli.Command(p, Destination, false));
        Assert.Contains("count 1", RemoteCli.Command(p with { Platform = CiscoPlatform.NXOS }, Destination, false));
    }

    [Fact]
    public void TraceChangeAfterGapAndReturn()
    {
        var route = new RemoteRoute();
        RemoteHop Run(string body) => route.Apply(RemoteCli.Trace("Tracing the route\n  1 " + body + "\n  2 " + Destination + " 14 msec", Destination), DateTimeOffset.Now)[0];
        var a = Run("192.0.2.1 3 msec");
        Assert.Null(a.LastRouteChange);
        Assert.Equal(0, Run("*").RouteChanges);
        Assert.Equal(0, Run("192.0.2.1 1 ms 192.0.2.2 2 ms").RouteChanges);
        var b = Run("192.0.2.2 12.75 ms");
        var change = Assert.Single(b.History);
        Assert.Equal(2, change.Skipped);
        Assert.Equal(9.75, change.Delta);
        Assert.Equal(1, b.Timeouts);
        Assert.Equal(2, b.Received);
        Assert.Equal(change.At, Run("*").LastRouteChange);
        Assert.Equal("Original IP", Run("192.0.2.1 1 ms").History[0].Observation);
        Run("192.0.2.2 12 ms");
        Assert.Equal("Possible ECMP", Run("192.0.2.1 2 ms").History[0].Observation);
        for (int i = 0; i < 130; i++) Run($"192.0.2.{2 - i % 2} 5 ms");
        var last = Run("192.0.2.1 5 ms");
        Assert.Equal(120, last.History.Length); Assert.Equal(134, last.RouteChanges);
    }
    [Fact]
    public void DifferentHopScopesAndShorterRoute()
    {
        var route = new RemoteRoute();
        var at = DateTimeOffset.Now;
        route.Apply(RemoteCli.Trace("1 192.0.2.1 1 msec\n2 203.0.113.8 7 msec", Destination), at);
        var next = route.Apply(RemoteCli.Trace("1 203.0.113.8 3 msec", Destination), at);
        Assert.Equal(1, next[0].RouteChanges); Assert.Equal("Reached", next[0].Status);
        Assert.Equal("Not sampled", next[1].Status); Assert.Equal(1, next[1].Sent);
        Assert.Throws<InvalidDataException>(() => RemoteCli.Trace("1 *\n3 *", Destination));
        Assert.Throws<InvalidDataException>(() => RemoteCli.Trace("% Invalid input", Destination));
        Assert.Equal(2, route.Rounds);
    }
    [Fact]
    public void UnknownAndMissingPingAreDistinct()
    {
        Assert.Equal((true, (double?)8), RemoteCli.Ping("Success rate is 100 percent (1/1), round-trip min/avg/max = 8/8/8 ms"));
        Assert.Equal((true, (double?)1.5), RemoteCli.Ping("1 packets transmitted, 1 packets received\nround-trip min/avg/max = 1.5/1.5/1.5 ms"));
        Assert.False(RemoteCli.Ping("Success rate is 0 percent (0/1)").Reply);
        Assert.Throws<InvalidDataException>(() => RemoteCli.Ping("SSH disconnected"));
    }
}

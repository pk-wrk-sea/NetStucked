using NetStucked.Core;
using NetStucked.Infrastructure;
using Xunit;

namespace NetStucked.Tests;

public sealed class Official100Tests
{
    private static string Hosts(int count) => string.Join('\n', Enumerable.Range(0, count).Select(i => $"10.{i / 65536}.{i / 256 % 256}.{i % 256} host-{i}"));
    [Fact] public void FourThousandTargetsFitAcrossPingPortAndTrace()
    {
        string text = Hosts(4096);
        Assert.Equal(4096, new ProbeSettings().MaxTargets);
        Assert.Equal(4096, TargetInputParser.Parse(text, new ProbeSettings().MaxTargets).Targets.Count);
        var ports = PortScanPlanner.Parse(text, "443", PortProtocol.TCP, true);
        Assert.True(ports.IsValid); Assert.Equal(4096, ports.Targets.Count);
        Assert.Equal(4096, TraceQueue.Parse(text).Count);
        Assert.Throws<ArgumentException>(() => TraceQueue.Parse(Hosts(4097)));
        Assert.False(TargetInputParser.Parse(Hosts(4097), 4096).IsValid);
        Assert.False(PortScanPlanner.Parse(Hosts(4097), "443", PortProtocol.TCP, true).IsValid);
        Assert.False(PortScanPlanner.Parse(text, "1-5", PortProtocol.TCP, true).IsValid);
    }
    [Fact] public void TraceQueueRejectsIpv6AndOversizedCidrsAndPreservesDescriptions()
    {
        Assert.Throws<ArgumentException>(() => TraceQueue.Parse("2001:db8::1"));
        Assert.Throws<ArgumentException>(() => TraceQueue.Parse("10.0.0.0/16"));
        Assert.Equal("my router", TraceQueue.Parse("192.0.2.1 my router\n192.0.2.1 duplicate").Single().Description);
        Assert.Equal(2, TraceQueue.Parse("192.0.2.0/31 point-to-point").Count);
    }
    [Fact] public void MacAndDnsAccept4096ButReject4097()
    {
        string macs = string.Join('\n', Enumerable.Range(0, 4096).Select(i => $"00:11:22:{i >> 16:X2}:{i >> 8 & 255:X2}:{i & 255:X2}"));
        Assert.Equal(4096, MacTextParser.Parse(macs).Count);
        Assert.Throws<ArgumentException>(() => MacTextParser.Parse(macs + "\n00:11:23:00:00:00"));
        Assert.Equal(4096, DiagnosticInput.Lines(string.Join('\n', Enumerable.Range(0,4096).Select(i => $"host{i}.example")),4096).Length);
        Assert.Throws<ArgumentException>(() => DiagnosticInput.Lines(string.Join('\n', Enumerable.Range(0,4097).Select(i => $"host{i}.example")),4096));
        Assert.True(DiagnosticInput.MaxDnsQueries >= 4096 * 4);
    }
    [Fact] public async Task QueueOwnsOnlyBoundedWorkersAndVisitsAll4096ExactlyOnce()
    {
        int active = 0, maximum = 0; int[] visits = new int[4096];
        await TraceQueue.RunAsync(Enumerable.Range(0,4096).ToArray(),5,async (i, token) =>
        {
            int current = Interlocked.Increment(ref active);
            int previous; do { previous = maximum; if (previous >= current) break; } while (Interlocked.CompareExchange(ref maximum,current,previous) != previous);
            try { await Task.Delay(1,token); Interlocked.Increment(ref visits[i]); }
            finally { Interlocked.Decrement(ref active); }
        },default);
        Assert.InRange(maximum,1,5); Assert.Equal(0,active); Assert.All(visits,n => Assert.Equal(1,n));
    }
    [Fact] public async Task QueueCancellationDrainsWorkersAndLeavesUnstartedDestinations()
    {
        using var stop = new CancellationTokenSource(); int entered = 0, active = 0;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = TraceQueue.RunAsync(Enumerable.Range(0,4096).ToArray(),2,async (_,token) =>
        {
            Interlocked.Increment(ref entered); if (Interlocked.Increment(ref active) == 2) started.TrySetResult();
            try { await Task.Delay(Timeout.Infinite,token); } finally { Interlocked.Decrement(ref active); }
        },stop.Token);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5)); await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
        Assert.Equal(2,entered); Assert.Equal(0,active);
    }
    [Theory] [InlineData(0)] [InlineData(6)]
    public void QueueRejectsUnboundedParallelism(int parallel) => Assert.Throws<ArgumentException>(() => { _ = TraceQueue.RunAsync(new[]{1},parallel,(_,_)=>ValueTask.CompletedTask,default); });
    [Fact] public async Task DisplaySettingsRoundTripWithoutRemovingLegacyData()
    {
        string path = Path.Combine(Path.GetTempPath(),"NetStucked-100-settings-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store = new UserSettingsStore(path); store.Preferences.UiZoomPercent=130; store.Preferences.TableDensity="Compact"; store.Preferences.WindowPreset="1366 × 768";
            store.Preferences.CollectorUsername1=@"example\legacy.user"; store.Preferences.TargetText=Hosts(4096); await store.SaveAsync();
            var read = new UserSettingsStore(path); Assert.Null(read.LoadError); Assert.Equal(130,read.Preferences.UiZoomPercent); Assert.Equal("Compact",read.Preferences.TableDensity);
            Assert.Equal("1366 × 768",read.Preferences.WindowPreset); Assert.Equal(@"example\legacy.user",read.Preferences.CollectorUsername1); Assert.Equal(4096,TargetInputParser.Parse(read.Preferences.TargetText,4096).Targets.Count);
        }
        finally { if (Directory.Exists(path)) Directory.Delete(path,true); }
    }
}

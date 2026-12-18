using NetStucked.Core;
using NetStucked.Infrastructure;
using System.Text.Json;
using Xunit;

namespace NetStucked.Tests;

public sealed class WifiHistoryTests : IDisposable
{
    private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("netstucked-wifi-history-");
    private readonly WifiNetworkKey _key = new(Guid.NewGuid(), "Office", "4142", "WPA2-Enterprise");
    private string PathName => Path.Combine(_temp.FullName, "wifi-attempts-v1.json");
    private WifiHistoryStore Open() => new(new UserSettingsStore(_temp.FullName));
    private WifiAttempt Record(int index)
    {
        var start = DateTimeOffset.UnixEpoch.AddMinutes(index);
        return new(Guid.NewGuid(), _key, start, start.AddSeconds(5), "NetStucked", WifiOutcome.Connected,
            "IP confirmed", "AES", "EAP-TLS", new() { IPv4 = "192.0.2.4", Obtained = start, HasUsableAddress = true },
            [new(WifiStage.Ip, WifiCheckpointState.Passed, TimeSpan.FromSeconds(2), "Adapter IP")]);
    }

    [Fact]
    public async Task IsolatesNetworksAndRestoresSnapshotWithoutSettings()
    {
        var store = Open();
        var attempt = Record(1);
        await store.SaveAsync(attempt);
        await store.SaveAsync(attempt);
        var reloaded = Open();
        foreach (var key in new[] { _key with { Adapter = Guid.NewGuid() }, _key with { Profile = "office" },
            _key with { SsidHex = "4143" }, _key with { Security = "Open" } })
            Assert.Empty(await reloaded.ReadAsync(key, default));
        var restored = Assert.Single(await reloaded.ReadAsync(_key, default));
        Assert.Equal(attempt.Details, restored.Details);
        Assert.Equal(attempt.Checkpoints, restored.Checkpoints);
        Assert.Equal(attempt.Id, restored.Id);
        Assert.Equal(PathName, Assert.Single(_temp.GetFiles()).FullName);
    }

    [Fact]
    public async Task ConcurrentSavesKeepNewestFiftyByStartTime()
    {
        var store = Open();
        var records = Enumerable.Range(0, 53).Select(Record).Reverse().ToArray();
        await Task.WhenAll(records.Select(store.SaveAsync));
        var restored = await Open().ReadAsync(_key, default);
        Assert.Equal(records.Take(50).Select(r => r.Id), restored.Select(r => r.Id));
    }

    [Fact]
    public async Task TrimsGlobalHistoryEvenWhenAllNetworksDiffer()
    {
        var records = Enumerable.Range(0, 500).Select(i => Record(i) with { Key = _key with { Profile = i.ToString() } }).ToArray();
        await File.WriteAllTextAsync(PathName, JsonSerializer.Serialize(records));
        await Open().SaveAsync(Record(501));
        Assert.Empty(await Open().ReadAsync(records.First().Key, default));
        Assert.Single(await Open().ReadAsync(_key, default));
        Assert.Equal(500, JsonSerializer.Deserialize<WifiAttempt[]>(await File.ReadAllBytesAsync(PathName))!.Length);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("[null]")]
    [InlineData("[{}]")]
    public async Task CorruptionCannotOverwriteExistingHistory(string invalid)
    {
        await File.WriteAllTextAsync(PathName, invalid);
        await Assert.ThrowsAnyAsync<Exception>(() => Open().SaveAsync(Record(0)));
        Assert.Equal(invalid, await File.ReadAllTextAsync(PathName));
    }

    [Fact]
    public async Task InvalidRecordAndCancelledReadPreserveExistingData()
    {
        var store = Open();
        await store.SaveAsync(Record(1));
        var bad = Record(2) with { Key = _key with { SsidHex = "XYZ" } };
        await Assert.ThrowsAsync<InvalidDataException>(() => store.SaveAsync(bad));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.ReadAsync(_key, new(true)));
        Assert.Single(await store.ReadAsync(_key, default));
    }

    [Fact]
    public async Task OldAndNewAttemptsRoundTripWithoutInventingLatency()
    {
        var old = JsonSerializer.Serialize(new[] { Record(1) }).Replace(",\"Measurements\":null", "");
        Assert.DoesNotContain("Measurements", old);
        await File.WriteAllTextAsync(PathName, old);
        var data = new WifiMeasurements("203.0.113.8", new("192.0.2.1", 5, 3, 1.5),
            new("", 0, 0, null), new("1.1.1.1", 5, 2, 24));
        await Open().SaveAsync(Record(2) with { Measurements = data });
        var attempts = await Open().ReadAsync(_key, default);
        Assert.Equal(data, attempts[0].Measurements);
        Assert.Null(attempts[1].Measurements);
        Assert.Equal("Partial reachability", data.Status);
        var bad = data with { Gateway = new("", 5, 0, 0) };
        await Assert.ThrowsAsync<InvalidDataException>(() => Open().SaveAsync(Record(3) with { Measurements = bad }));
        Assert.Equal(2, (await Open().ReadAsync(_key, default)).Count);
    }

    public void Dispose()
    {
        File.Delete(PathName);
        _temp.Delete();
    }
}

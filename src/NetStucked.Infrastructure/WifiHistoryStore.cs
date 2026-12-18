using System.Text.Json;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed class WifiHistoryStore(UserSettingsStore settings)
{
    private const int MaxBytes = 8 * 1024 * 1024;
    private const int MaxRecords = 500;
    private const int PerProfile = 50;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path = Path.Combine(settings.DirectoryPath, "wifi-attempts-v1.json");

    public async Task<IReadOnlyList<WifiAttempt>> ReadAsync(WifiNetworkKey key, CancellationToken token)
    {
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            var entries = await LoadAsync(token).ConfigureAwait(false);
            return entries.Where(attempt => attempt.Key == key).OrderByDescending(a => a.Started).Take(PerProfile).ToArray();
        }
        finally { _gate.Release(); }
    }

    public async Task SaveAsync(WifiAttempt entry)
    {
        if (Invalid(entry)) throw new InvalidDataException("Invalid Wi-Fi record.");
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var entries = await LoadAsync(CancellationToken.None).ConfigureAwait(false);
            entries.RemoveAll(old => old.Id == entry.Id);
            entries.Add(entry);
            var limited = entries.OrderByDescending(a => a.Started).GroupBy(a => a.Key)
                .SelectMany(g => g.Take(PerProfile)).OrderByDescending(a => a.Started).Take(MaxRecords).ToList();
            var bytes = JsonSerializer.SerializeToUtf8Bytes(limited);
            while (bytes.Length > MaxBytes && limited.Count > 1)
            {
                limited.RemoveRange(limited.Count * 3 / 4, limited.Count - limited.Count * 3 / 4);
                bytes = JsonSerializer.SerializeToUtf8Bytes(limited);
            }
            if (bytes.Length > MaxBytes) throw new InvalidDataException("Wi-Fi record exceeds the size limit.");
            Directory.CreateDirectory(settings.DirectoryPath);
            string temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temp, bytes).ConfigureAwait(false);
                await AtomicFileReplace.MoveAsync(temp, _path, CancellationToken.None).ConfigureAwait(false);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        finally { _gate.Release(); }
    }

    private async Task<List<WifiAttempt>> LoadAsync(CancellationToken token)
    {
        if (!File.Exists(_path)) return [];
        if (new FileInfo(_path).Length > MaxBytes) throw new InvalidDataException("Oversized Wi-Fi history.");
        var bytes = await File.ReadAllBytesAsync(_path, token).ConfigureAwait(false);
        var entries = JsonSerializer.Deserialize<List<WifiAttempt>>(bytes);
        if (entries is null || entries.Count > MaxRecords || entries.Any(Invalid))
            throw new InvalidDataException("Invalid Wi-Fi history.");
        return entries;
    }

    private static bool InvalidEcho(WifiEcho? echo) => echo is null || echo.Target is null or { Length: > 80 } ||
        echo.Attempts is < 0 or > 5 || echo.Replies < 0 || echo.Replies > echo.Attempts ||
        (echo.Replies == 0) != (echo.AverageMs is null) || echo.AverageMs is < 0 or > 60000;

    private static bool Invalid(WifiAttempt a) =>
            a is null || a.Id == Guid.Empty || a.Key is null || a.Key.Adapter == Guid.Empty ||
            a.Key.Profile is null or { Length: > 256 } || a.Key.SsidHex is not { Length: > 0 and <= 64 } ||
            a.Key.SsidHex.Length % 2 != 0 || !a.Key.SsidHex.All(Uri.IsHexDigit) || a.Key.Security is null || a.Source is null || a.Summary is null ||
            a.Measurements is { } m && (m.PublicIp is null or { Length: > 64 } || InvalidEcho(m.Gateway) ||
                InvalidEcho(m.Google) || InvalidEcho(m.Cloudflare)) ||
            a.Checkpoints is null or { Length: > 6 } || !Enum.IsDefined(a.Outcome) ||
            a.Checkpoints.Any(c => c is null || !Enum.IsDefined(c.Stage) || !Enum.IsDefined(c.State) || c.Evidence is null);
}

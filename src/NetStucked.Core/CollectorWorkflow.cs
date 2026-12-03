using System.Collections.Immutable;
using System.Net;

namespace NetStucked.Core;

public static class CollectorProfiles
{
    public static IReadOnlyList<string> Names { get; } = ["Cisco IOS-XE", "Cisco NX-OS", "Cisco IOS Software", "Cisco IOS XR Software"];
    public static string Engine(string value) => value.Trim().ToLowerInvariant() switch
    {
        "ios-xe" or "cisco ios-xe" => "Cisco IOS-XE",
        "nxos" or "cisco nx-os" => "Cisco NX-OS",
        "ios" or "cisco ios" or "cisco ios software" => "Cisco IOS",
        "ios-xr" or "cisco ios xr" or "cisco ios xr software" => "Cisco IOS XR",
        _ => ""
    };
    public static string Display(string value) => Engine(value) switch { "Cisco IOS" => Names[2], "Cisco IOS XR" => Names[3], var other => other };
}
public sealed record CollectorInput(int SourceRow, string Label, string Address, string Profile, string Port, string AuthSlot, string Description)
{
    public CollectorTarget Target => new(SourceRow, IPAddress.Parse(Address.Trim()).ToString(), int.Parse(Port), Label.Length > 0 ? Label + " " + Description : Description,
        AuthSlot.Equals("AUTH2", StringComparison.OrdinalIgnoreCase) ? 2 : 1, CollectorProfiles.Engine(Profile));
}
public sealed record CollectorValidation(CollectorInput Input, ImmutableArray<string> Errors, ImmutableArray<string> Warnings)
{ public string State => Errors.Length > 0 ? "Error" : Warnings.Length > 0 ? "Warning" : "Ready"; }
public static class CollectorInputValidation
{
    public static ImmutableArray<CollectorValidation> Validate(IEnumerable<CollectorInput> source)
    {
        var rows = source.ToArray(); if (rows.Length is < 1 or > 256) throw new ArgumentException("Import 1–256 device rows.");
        var addresses = rows.Where(r => IPAddress.TryParse(r.Address.Trim(), out var a) && a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            .GroupBy(r => IPAddress.Parse(r.Address.Trim()).ToString()).Where(g => g.Count() > 1).ToDictionary(g => g.Key, g => g.Select(r => r.SourceRow).ToArray());
        return rows.Select(r =>
        {
            var errors = ImmutableArray.CreateBuilder<string>(); var warnings = ImmutableArray.CreateBuilder<string>();
            if (!IPAddress.TryParse(r.Address.Trim(), out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || r.Address.Contains('/') || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.Broadcast) || ip.GetAddressBytes()[0] >= 224
                || !System.Text.RegularExpressions.Regex.IsMatch(r.Address.Trim(), @"^(0|[1-9]\d{0,2})(\.(0|[1-9]\d{0,2})){3}$")) errors.Add("Invalid IPv4 address; no CIDR or hostname.");
            else if (addresses.TryGetValue(ip.ToString(), out var duplicates)) errors.Add("IP Dup: source rows " + string.Join(", ", duplicates));
            if (CollectorProfiles.Engine(r.Profile).Length == 0) errors.Add("Missing/unsupported profile; choose one of the four Cisco profiles.");
            if (!int.TryParse(r.Port, out int port) || port is < 1 or > 65535 || r.Port.Any(c => !char.IsAsciiDigit(c))) errors.Add("Port must be an integer 1–65535.");
            if (!r.AuthSlot.Equals("AUTH1", StringComparison.OrdinalIgnoreCase) && !r.AuthSlot.Equals("AUTH2", StringComparison.OrdinalIgnoreCase)) errors.Add("Auth slot must be AUTH1 or AUTH2.");
            if (new[] { r.Label, r.Address, r.Profile, r.Port, r.AuthSlot, r.Description }.Any(v => v.Length > 1024 || v.Any(char.IsControl) || v.TrimStart().StartsWith('='))) errors.Add("Formula/control character or oversized field is not accepted.");
            if (r.Label.Length == 0) warnings.Add("Hostname/label is blank; the observed device hostname will be used when available.");
            return new CollectorValidation(r, errors.ToImmutable(), warnings.ToImmutable());
        }).ToImmutableArray();
    }
}
public sealed record CollectorPingObservation(int SourceRow, string State, int Sent, int Received, double? Min, double? Average, double? Max, DateTimeOffset CheckedAt)
{ public double? Loss => Sent == 0 ? null : (Sent - Received) * 100d / Sent; }
public sealed record CollectorAuthObservation(int SourceRow, string State, string Trust, string Detail, DateTimeOffset CheckedAt);
public interface ICollectorPingProbe { Task<double?> SendAsync(IPAddress address, CancellationToken token); }
public interface ICollectorAuthProbe { Task VerifyAsync(CollectorOptions options, CollectorTarget target, CollectorCredentials credentials, CancellationToken token); }
public sealed class CollectorPreflight(ICollectorPingProbe ping, ICollectorAuthProbe auth)
{
    public static void ValidateLimits(int count, int parallel)
    { if (count is < 4 or > 10 || parallel is < 1 or > 8) throw new ArgumentException("Ping count must be 4–10 and Parallel must be 1–8."); }
    public async Task PingAsync(IEnumerable<CollectorInput> inputs, int count, int parallel, Action<CollectorPingObservation> progress, CancellationToken token)
    {
        ValidateLimits(count, parallel); var rows = inputs.ToArray();
        if (rows.Length is < 1 or > 256) throw new ArgumentException("Select 1–256 devices.");
        await Parallel.ForEachAsync(rows, new ParallelOptions { MaxDegreeOfParallelism = parallel, CancellationToken = token }, async (row, stop) =>
        {
            int sent = 0; var times = new List<double>(); string state = "No reply";
            try
            {
                for (int i = 0; i < count; i++)
                {
                    stop.ThrowIfCancellationRequested(); sent++;
                    if (await ping.SendAsync(IPAddress.Parse(row.Address.Trim()), stop).ConfigureAwait(false) is { } time) times.Add(time);
                    if (i + 1 < count) await Task.Delay(200, stop).ConfigureAwait(false);
                }
                state = times.Count == count ? "Pass" : times.Count > 0 ? "Partial reply" : "No reply";
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { state = "Cancelled"; }
            catch (Exception ex) when (ex is not OutOfMemoryException) { state = "Error"; }
            progress(new(row.SourceRow, state, sent, times.Count, times.Count > 0 ? times.Min() : null, times.Count > 0 ? times.Average() : null, times.Count > 0 ? times.Max() : null, DateTimeOffset.UtcNow));
        }).ConfigureAwait(false);
    }
    public async Task AuthAsync(IEnumerable<CollectorInput> inputs, CollectorOptions options, CollectorCredentials auth1, CollectorCredentials? auth2, Action<CollectorAuthObservation> progress, CancellationToken token)
    {
        ValidateLimits(4, options.Concurrency); var rows = inputs.ToArray();
        if (rows.Length is < 1 or > 256) throw new ArgumentException("Select 1–256 devices.");
        await Parallel.ForEachAsync(rows, new ParallelOptions { MaxDegreeOfParallelism = options.Concurrency, CancellationToken = token }, async (row, stop) =>
        {
            string state = "Pass", trust = "Verified", detail = "SSH password authentication succeeded; command permission is not checked. Session closed; collection authenticates again.";
            try
            {
                var credentials = row.AuthSlot.Equals("AUTH2", StringComparison.OrdinalIgnoreCase) ? auth2 ?? throw new ArgumentException("Configure AUTH2 first.") : auth1;
                await auth.VerifyAsync(options, row.Target, credentials, stop).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { state = "Cancelled"; trust = "Not established"; detail = "Cancelled; no automatic credential retry."; }
            catch (CollectorException ex) { state = ex.Failure == CollectorFailure.AuthenticationRejected ? "Rejected" : ex.Failure.ToString(); trust = ex.Failure == CollectorFailure.AuthenticationRejected ? "Verified" : "Not established"; detail = "Verification failed: " + ex.Failure + "; no automatic retry."; }
            catch (Exception ex) when (ex is not OutOfMemoryException) { state = "Error"; trust = "Not established"; detail = "Verification could not complete; check AUTH slot, runtime and connection settings."; }
            progress(new(row.SourceRow, state, trust, detail, DateTimeOffset.UtcNow));
        }).ConfigureAwait(false);
    }
}
public sealed record CollectorReportRow(CollectorValidation Validation, bool Selected, bool PingOverride, CollectorPingObservation? Ping, CollectorAuthObservation? Auth, CollectorResult? Collection, string SkipReason);
public sealed record CollectorWorkflowReport(Guid Id, string Source, string SourceHash, DateTimeOffset ImportedAt, int PingCount, int Parallel, DateTimeOffset ExportedAt, ImmutableArray<CollectorReportRow> Rows);

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.IO.Compression;
using System.Net;
using System.Xml.Linq;
using NetStucked.Core;
using NetStucked.Infrastructure;
using Xunit;

namespace NetStucked.Tests;

public sealed class CollectorWorkflowTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "NetStucked-collector-workflow-" + Guid.NewGuid().ToString("N"));
    public CollectorWorkflowTests() => Directory.CreateDirectory(_directory);
    private static CollectorInput Input(int row = 2, string ip = "192.0.2.10", string profile = "ios-xe", string port = "22", string auth = "AUTH1") => new(row, "SW-01", ip, profile, port, auth, "Owned fixture");
    [Fact] public void DuplicateIpIsReportedOnEverySourceRowIncludingDifferentPorts()
    {
        var result = CollectorInputValidation.Validate([Input(2), Input(7, port: "2222"), Input(9, "192.0.2.30")]);
        Assert.All(result.Take(2), r => Assert.Contains(r.Errors, e => e.Contains("IP Dup") && e.Contains("2, 7")));
        Assert.Empty(result[2].Errors);
    }
    [Theory]
    [InlineData("ios-xe", "Cisco IOS-XE")][InlineData("nxos", "Cisco NX-OS")][InlineData("ios", "Cisco IOS Software")][InlineData("ios-xr", "Cisco IOS XR Software")]
    public void FourNamedProfilesRetainLegacyAliases(string alias, string name)
    { Assert.Equal(name, CollectorProfiles.Display(alias)); Assert.Equal(CollectorProfiles.Engine(alias), CollectorProfiles.Engine(name)); }
    [Theory]
    [InlineData("192.0.2.999", "ios", "22", "AUTH1")][InlineData("192.0.2.1/24", "ios", "22", "AUTH1")]
    [InlineData("example.test", "ios", "22", "AUTH1")][InlineData("192.0.2.1", "huawei", "22", "AUTH1")]
    [InlineData("192.0.2.1", "ios", "70000", "AUTH1")][InlineData("192.0.2.1", "ios", "22", "AUTH3")]
    public void InvalidRowsBlockWithoutBeingDiscarded(string ip, string profile, string port, string auth)
    { var r = Assert.Single(CollectorInputValidation.Validate([Input(ip: ip, profile: profile, port: port, auth: auth)])); Assert.Equal("Error", r.State); }
    [Fact] public void EmptyOptionalLabelIsAWarningAndNotAnError()
    { var r = Assert.Single(CollectorInputValidation.Validate([Input() with { Label = "" }])); Assert.Equal("Warning", r.State); }
    [Theory][InlineData(4)][InlineData(7)][InlineData(10)]
    public async Task PingSendsExactlySelectedCountWithoutEarlySuccessStop(int count)
    {
        var ping = new PingProbe(); var result = new ConcurrentBag<CollectorPingObservation>();
        await new CollectorPreflight(ping, new AuthProbe()).PingAsync([Input()], count, 1, result.Add, default);
        var r = Assert.Single(result); Assert.Equal(count, ping.Calls); Assert.Equal(count, r.Sent); Assert.Equal(count, r.Received); Assert.Equal(0d, r.Loss); Assert.Equal("Pass", r.State);
    }
    [Fact] public async Task PartialReplyAndNoReplyStayDistinctAndKeepMeasurements()
    {
        var result = new ConcurrentBag<CollectorPingObservation>();
        await new CollectorPreflight(new PingProbe { Silence = true }, new AuthProbe()).PingAsync([Input()], 4, 1, result.Add, default);
        var silent = Assert.Single(result); Assert.Equal("No reply", silent.State); Assert.Null(silent.Average); Assert.Equal(100d, silent.Loss);
        result.Clear(); await new CollectorPreflight(new PingProbe { Alternate = true }, new AuthProbe()).PingAsync([Input()], 4, 1, result.Add, default);
        var partial = Assert.Single(result); Assert.Equal("Partial reply", partial.State); Assert.Equal(2, partial.Received); Assert.Equal(50d, partial.Loss);
    }
    [Theory][InlineData(1)][InlineData(2)][InlineData(8)]
    public async Task AuthParallelIsBoundedAndUsernamePunctuationIsPreserved(int parallel)
    {
        var auth = new AuthProbe(); var progress = new ConcurrentBag<CollectorAuthObservation>();
        var rows = Enumerable.Range(2, 12).Select(i => Input(i, "192.0.2." + i));
        await new CollectorPreflight(new PingProbe(), auth).AuthAsync(rows, new(CollectorProtocol.Ssh, "Cisco IOS-XE", _directory, parallel), new(@"pttdigital\zwarakorn.se", "owned-password", ""), null, progress.Add, default);
        Assert.Equal(12, auth.Calls); Assert.InRange(auth.Peak, 1, parallel); Assert.All(auth.Users, u => Assert.Equal(@"pttdigital\zwarakorn.se", u)); Assert.All(progress, p => Assert.Equal("Pass", p.State));
    }
    [Fact] public async Task RejectedAuthIsNotRetriedAndNoCollectionInterfaceIsInvoked()
    {
        var auth = new AuthProbe { Reject = true }; var progress = new ConcurrentBag<CollectorAuthObservation>();
        await new CollectorPreflight(new PingProbe(), auth).AuthAsync([Input()], new(CollectorProtocol.Ssh, "Cisco IOS-XE", _directory), new("fixture", "owned-password", ""), new("unused", "unused", ""), progress.Add, default);
        Assert.Equal(1, auth.Calls); Assert.Equal("Rejected", Assert.Single(progress).State);
    }
    [Theory][InlineData(3, 2)][InlineData(11, 2)][InlineData(4, 0)][InlineData(4, 9)]
    public void OutOfRangeSettingsAreRejected(int count, int parallel) => Assert.Throws<ArgumentException>(() => CollectorPreflight.ValidateLimits(count, parallel));
    [Fact] public async Task TemplateIsEmptyHasFourProfilesAndDropdownsAndRejectsCredentialColumns()
    {
        string path = Path.Combine(_directory, "template.xlsx"); await CollectorWorkbook.TemplateAsync(path, default);
        var file = await CoverageImport.ReadAsync(path, default); Assert.Equal(3, file.Sheets.Length); Assert.Single(file.Sheets[0].Rows); Assert.Equal(5, file.Sheets[2].Rows.Length);
        using (var zip = ZipFile.OpenRead(path)) { string xml = await new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open()).ReadToEndAsync(); Assert.Contains("C2:C257", xml); Assert.Contains("CollectorProfiles", xml); }
        await Assert.ThrowsAsync<IOException>(() => CollectorWorkbook.ReadAsync(path, default));
        string csv = Path.Combine(_directory, "bad.csv"); await File.WriteAllTextAsync(csv, "IP Address,Profile,Port,Auth slot,Password\n192.0.2.10,ios,22,AUTH1,do-not-import");
        await Assert.ThrowsAsync<IOException>(() => CollectorWorkbook.ReadAsync(csv, default));
        await Assert.ThrowsAsync<IOException>(() => CollectorWorkbook.TemplateAsync(path, default));
    }
    [Fact] public async Task ImportPreservesDuplicateRowsAndDoesNotRunOrEvaluateAnything()
    {
        string path = Path.Combine(_directory, "devices.csv");
        await File.WriteAllTextAsync(path, "Hostname / Label,IP Address,Profile,Port,Auth slot,Description\nA,192.0.2.10,ios,22,AUTH1,first\nB,192.0.2.10,nxos,2222,AUTH2,second\n");
        var input = await CollectorWorkbook.ReadAsync(path, default); Assert.Equal(2, input.Rows.Length); Assert.Equal(64, input.Hash.Length); Assert.Equal(new[] { 2, 3 }, input.Rows.Select(r => r.SourceRow)); Assert.All(CollectorInputValidation.Validate(input.Rows), r => Assert.NotEmpty(r.Errors));
        await File.WriteAllTextAsync(path, "IP Address,Profile,Port,Auth slot\n=1+1,ios,22,AUTH1"); await Assert.ThrowsAsync<IOException>(() => CollectorWorkbook.ReadAsync(path, default));
    }
    [Fact] public async Task FiveSheetReportKeepsSkippedRowsAndExactSourceIdentityWithoutSecrets()
    {
        string source = Path.Combine(_directory, "source.csv"), reportPath = Path.Combine(_directory, "report.xlsx");
        var input = Input(); var validation = Assert.Single(CollectorInputValidation.Validate([input]));
        var report = new CollectorWorkflowReport(Guid.NewGuid(), source, "source-hash", DateTimeOffset.UtcNow, 10, 8, DateTimeOffset.UtcNow, [new(validation, false, false, new(2, "No reply", 10, 0, null, null, null, DateTimeOffset.UtcNow), new(2, "Rejected", "Verified", "Rejected; no retry", DateTimeOffset.UtcNow), null, "Auth rejected; explicitly skipped")]);
        await CollectorWorkbook.ReportAsync(reportPath, report, default); var file = await CoverageImport.ReadAsync(reportPath, default);
        Assert.Equal(new[] { "Summary", "Data Validation", "Ping Verify", "Auth Verify", "Collection" }, file.Sheets.Select(s => s.Name));
        Assert.All(file.Sheets.Skip(1), s => Assert.Equal(2, s.Rows.Length)); Assert.Contains(file.Sheets[^1].Rows[1].Values, v => v == "Skipped");
        await Assert.ThrowsAsync<IOException>(() => CollectorWorkbook.ReportAsync(source, report, default));
    }
    private sealed class PingProbe : ICollectorPingProbe
    {
        public int Calls; public bool Silence, Alternate;
        public Task<double?> SendAsync(IPAddress address, CancellationToken token) { token.ThrowIfCancellationRequested(); int n = Interlocked.Increment(ref Calls); return Task.FromResult<double?>(Silence || Alternate && n % 2 == 0 ? null : 2); }
    }
    private sealed class AuthProbe : ICollectorAuthProbe
    {
        public int Calls, Peak, Active; public bool Reject; public ConcurrentBag<string> Users = [];
        public async Task VerifyAsync(CollectorOptions options, CollectorTarget target, CollectorCredentials credentials, CancellationToken token)
        {
            Interlocked.Increment(ref Calls); Users.Add(credentials.Username); int active = Interlocked.Increment(ref Active); int old;
            do { old = Peak; if (old >= active) break; } while (Interlocked.CompareExchange(ref Peak, active, old) != old);
            try { await Task.Delay(30, token); if (Reject) throw new CollectorException(CollectorFailure.AuthenticationRejected, "Owned rejection"); }
            finally { Interlocked.Decrement(ref Active); }
        }
    }
    public void Dispose() => Directory.Delete(_directory, true);
}

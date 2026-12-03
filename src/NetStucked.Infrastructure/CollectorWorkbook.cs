using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed record CollectorImport(string Path, string Hash, DateTimeOffset ImportedAt, ImmutableArray<CollectorInput> Rows);
public static class CollectorWorkbook
{
    private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private sealed record Sheet(string Name, string[] Headers, IEnumerable<string[]> Rows);
    private static readonly string[] Headers = ["Hostname / Label", "IP Address", "Profile", "Port", "Auth slot", "Description"];
    private static string Key(string s) => string.Concat(s.Where(char.IsAsciiLetterOrDigit)).ToLowerInvariant();
    public static async Task<CollectorImport> ReadAsync(string path, CancellationToken token)
    {
        var file = await CoverageImport.ReadAsync(path, token).ConfigureAwait(false);
        var sheet = file.Sheets.FirstOrDefault(s => s.Name.Equals("Devices", StringComparison.OrdinalIgnoreCase)) ?? (file.Sheets.Length == 1 ? file.Sheets[0] : throw new IOException("Choose a workbook with a Devices sheet."));
        var instructions = file.Sheets.FirstOrDefault(s => s.Name == "Instructions");
        if (instructions is not null && instructions.Rows.Any(r => r.Values.Length > 1 && r.Values[0] == "Schema" && r.Values[1] != "NetStucked.Collector.v2")) throw new IOException("Unsupported Collector template schema.");
        if (sheet.Rows.Length == 0) throw new IOException("Device file has no header row.");
        var header = sheet.Rows[0].Values.Select(Key).ToArray();
        var allowed = Headers.Select(Key).ToArray();
        if (header.Distinct().Count() != header.Length || header.Any(h => !allowed.Contains(h)) || new[] { "ipaddress", "profile", "port", "authslot" }.Any(h => !header.Contains(h)))
            throw new IOException("Invalid/missing/duplicate headers. Use the exported template; credential columns are not accepted.");
        string Field(CoverageSourceRow row, string name) { int i = Array.IndexOf(header, Key(name)); return i >= 0 && i < row.Values.Length ? row.Values[i] : ""; }
        var rows = ImmutableArray.CreateBuilder<CollectorInput>();
        foreach (var row in sheet.Rows.Skip(1))
        {
            token.ThrowIfCancellationRequested(); if (row.Values.All(string.IsNullOrWhiteSpace)) continue;
            if (row.Values.Length > header.Length || row.Values.Any(v => v.TrimStart().StartsWith('='))) throw new IOException($"Source row {row.Number}: formulas or extra columns are not accepted.");
            rows.Add(new(row.Number, Field(row, Headers[0]), Field(row, Headers[1]).Trim(), Field(row, Headers[2]).Trim(), Field(row, Headers[3]).Trim(), Field(row, Headers[4]).Trim(), Field(row, Headers[5])));
            if (rows.Count > 256) throw new IOException("Maximum 256 device rows, including invalid and duplicate rows. Split the file.");
        }
        if (rows.Count == 0) throw new IOException("The Devices sheet is empty. Fill in device rows before importing.");
        return new(file.Path, file.Sha256, file.ImportedAt, rows.ToImmutable());
    }
    public static Task TemplateAsync(string path, CancellationToken token) => WriteAsync(path,
    [new("Devices", Headers, []), new("Instructions", ["Item", "Value"],
        [["Schema", "NetStucked.Collector.v2"], ["Required", "IP Address / Profile / Port / Auth slot"], ["Limits", "1–256 IPv4 devices. Ping 4–10 (default 4); Parallel 1–8 (default 2)."],
        ["Example only", "CORE-SW-01 | 192.0.2.10 | Cisco IOS-XE | 22 | AUTH1 | Core switch"], ["Duplicate policy", "All rows sharing an IP are errors, even with different ports; select or correct explicitly."],
        ["Credentials", "Enter username/password in the app only. Usernames such as DOMAIN\\user.name are preserved exactly. No password/enable secret in template/report."],
        ["Workflow", "Import > Data verify > Ping > SSH trust > Auth > review > Start > Report. Auth pass is not command permission."], ["Source", "Plain recognized headers and legacy ios/ios-xe/nxos/ios-xr aliases are accepted."]]),
        new("Profiles", ["Profile", "Auth slot"], CollectorProfiles.Names.Select((n, i) => new[] { n, i < 2 ? "AUTH" + (i + 1) : "" }))], true, token);
    public static Task ReportAsync(string path, CollectorWorkflowReport report, CancellationToken token)
    {
        if (Path.GetFullPath(path).Equals(Path.GetFullPath(report.Source), StringComparison.OrdinalIgnoreCase)) throw new IOException("Never overwrite the imported source.");
        string Time(DateTimeOffset? t) => t?.ToString("O", CultureInfo.InvariantCulture) ?? "Not checked";
        string Number(double? n) => n?.ToString("0.###", CultureInfo.InvariantCulture) ?? "";
        string[] Identity(CollectorReportRow r) => [report.Id.ToString(), r.Validation.Input.SourceRow.ToString(CultureInfo.InvariantCulture), r.Validation.Input.Address];
        string[] IdHeaders = ["Run ID", "Source row", "IP Address"];
        var rows = report.Rows;
        return WriteAsync(path,
        [new("Summary", ["Item", "Value"], [["Run ID", report.Id.ToString()], ["Source", report.Source], ["Source SHA256", report.SourceHash], ["Imported UTC", Time(report.ImportedAt)], ["Exported UTC", Time(report.ExportedAt)], ["Ping count", report.PingCount.ToString()], ["Parallel", report.Parallel.ToString()], ["Rows", rows.Length.ToString()], ["Data errors", rows.Count(r => r.Validation.Errors.Length > 0).ToString()], ["Auth Pass", rows.Count(r => r.Auth?.State == "Pass").ToString()], ["Completed", rows.Count(r => r.Collection?.State == CollectorDeviceState.Completed).ToString()], ["Collection", rows.Any(r => r.Collection is not null) ? "See per-device results; failed/partial/cancelled remain explicit." : "Not started"], ["Scope", "Ping reachability and SSH login are separate from command permission and collection success. No passwords or config contents in this workbook."]]),
        new("Data Validation", IdHeaders.Concat(["Label", "Profile", "Port", "Auth slot", "State", "Errors", "Warnings", "Selected"]).ToArray(), rows.Select(r => Identity(r).Concat([r.Validation.Input.Label, r.Validation.Input.Profile, r.Validation.Input.Port, r.Validation.Input.AuthSlot, r.Validation.State, string.Join("; ", r.Validation.Errors), string.Join("; ", r.Validation.Warnings), r.Selected.ToString()]).ToArray())),
        new("Ping Verify", IdHeaders.Concat(["State", "Sent", "Received", "Loss %", "RTT min ms", "RTT avg ms", "RTT max ms", "Checked UTC", "Explicit SSH override"]).ToArray(), rows.Select(r => Identity(r).Concat([r.Ping?.State ?? "Not checked", r.Ping?.Sent.ToString() ?? "", r.Ping?.Received.ToString() ?? "", Number(r.Ping?.Loss), Number(r.Ping?.Min), Number(r.Ping?.Average), Number(r.Ping?.Max), Time(r.Ping?.CheckedAt), r.PingOverride.ToString()]).ToArray())),
        new("Auth Verify", IdHeaders.Concat(["Auth slot", "SSH trust", "Auth state", "Checked UTC", "Detail"]).ToArray(), rows.Select(r => Identity(r).Concat([r.Validation.Input.AuthSlot, r.Auth?.Trust ?? "Not checked", r.Auth?.State ?? "Not checked", Time(r.Auth?.CheckedAt), r.Auth?.Detail ?? "No login attempted."]).ToArray())),
        new("Collection", IdHeaders.Concat(["Data", "Ping", "Auth", "Collection", "Detail", "Started UTC", "Finished UTC", "Bytes", "TXT", "JSON", "SHA256"]).ToArray(), rows.Select(r => Identity(r).Concat([r.Validation.State, r.Ping?.State ?? "Not checked", r.Auth?.State ?? "Not checked", r.Collection?.State.ToString() ?? (r.SkipReason.Length > 0 ? "Skipped" : "Not started"), r.Collection?.Detail ?? r.SkipReason, Time(r.Collection?.Started), Time(r.Collection?.Finished), r.Collection?.Bytes.ToString() ?? "", r.Collection?.TxtPath ?? "", r.Collection?.JsonPath ?? "", r.Collection?.Sha256 ?? ""]).ToArray()))], false, token);
    }
    private static Task WriteAsync(string path, Sheet[] sheets, bool template, CancellationToken token) => Task.Run(() =>
    {
        if (!Path.GetExtension(path).Equals(".xlsx", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Use an .xlsx destination.");
        if (File.Exists(path)) throw new IOException("Choose a new filename. Existing files are never overwritten.");
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                void Xml(string name, XElement node) { token.ThrowIfCancellationRequested(); using var s = zip.CreateEntry(name).Open(); using var w = XmlWriter.Create(s, new() { Encoding = new UTF8Encoding(false), CheckCharacters = true }); new XDocument(node).Save(w); }
                XNamespace types = "http://schemas.openxmlformats.org/package/2006/content-types", rel = "http://schemas.openxmlformats.org/package/2006/relationships", docRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
                Xml("[Content_Types].xml", new(types + "Types", new XElement(types + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")), new XElement(types + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")), new XElement(types + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")), sheets.Select((_, i) => new XElement(types + "Override", new XAttribute("PartName", $"/xl/worksheets/sheet{i + 1}.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")))));
                Xml("_rels/.rels", new(rel + "Relationships", new XElement(rel + "Relationship", new XAttribute("Id", "rId1"), new XAttribute("Type", docRel.NamespaceName + "/officeDocument"), new XAttribute("Target", "xl/workbook.xml"))));
                Xml("xl/workbook.xml", new(Ns + "workbook", new XAttribute(XNamespace.Xmlns + "r", docRel), new XElement(Ns + "sheets", sheets.Select((s, i) => new XElement(Ns + "sheet", new XAttribute("name", s.Name), new XAttribute("sheetId", i + 1), new XAttribute(docRel + "id", "rId" + (i + 1))))), template ? new XElement(Ns + "definedNames", new XElement(Ns + "definedName", new XAttribute("name", "CollectorProfiles"), "'Profiles'!$A$2:$A$5"), new XElement(Ns + "definedName", new XAttribute("name", "CollectorAuthSlots"), "'Profiles'!$B$2:$B$3")) : null));
                Xml("xl/_rels/workbook.xml.rels", new(rel + "Relationships", sheets.Select((_, i) => new XElement(rel + "Relationship", new XAttribute("Id", "rId" + (i + 1)), new XAttribute("Type", docRel.NamespaceName + "/worksheet"), new XAttribute("Target", $"worksheets/sheet{i + 1}.xml")))));
                for (int i = 0; i < sheets.Length; i++)
                {
                    var sheet = sheets[i]; int n = 0;
                    var records = new[] { sheet.Headers }.Concat(sheet.Rows).Select(values =>
                    {
                        token.ThrowIfCancellationRequested(); n++;
                        if (n > 2048 || values.Length != sheet.Headers.Length) throw new IOException("Report exceeds row/column bounds.");
                        return new XElement(Ns + "row", new XAttribute("r", n), values.Select((v, c) => new XElement(Ns + "c", new XAttribute("r", Column(c) + n), new XAttribute("t", "inlineStr"), new XElement(Ns + "is", new XElement(Ns + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), v.Length <= 32767 ? v : throw new IOException("Cell exceeds Excel text limit."))))));
                    }).ToArray();
                    var node = new XElement(Ns + "worksheet", new XElement(Ns + "sheetViews", new XElement(Ns + "sheetView", new XAttribute("workbookViewId", "0"), new XElement(Ns + "pane", new XAttribute("ySplit", "1"), new XAttribute("topLeftCell", "A2"), new XAttribute("state", "frozen")))), new XElement(Ns + "cols", sheet.Headers.Select((_, c) => new XElement(Ns + "col", new XAttribute("min", c + 1), new XAttribute("max", c + 1), new XAttribute("width", 25), new XAttribute("customWidth", "1")))), new XElement(Ns + "sheetData", records), new XElement(Ns + "autoFilter", new XAttribute("ref", $"A1:{Column(sheet.Headers.Length - 1)}{n}")));
                    if (template && i == 0) node.Add(new XElement(Ns + "dataValidations", new XAttribute("count", 2), Validation("C2:C257", "CollectorProfiles"), Validation("E2:E257", "CollectorAuthSlots")));
                    Xml($"xl/worksheets/sheet{i + 1}.xml", node);
                }
            }
            token.ThrowIfCancellationRequested(); File.Move(temp, path, false);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }, token);
    private static XElement Validation(string range, string name) => new(Ns + "dataValidation", new XAttribute("type", "list"), new XAttribute("allowBlank", "0"), new XAttribute("showErrorMessage", "1"), new XAttribute("errorStyle", "stop"), new XAttribute("sqref", range), new XElement(Ns + "formula1", name));
    private static string Column(int c) { string text = ""; do { text = (char)('A' + c % 26) + text; c = c / 26 - 1; } while (c >= 0); return text; }
}

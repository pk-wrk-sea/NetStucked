namespace NetStucked.Infrastructure;

public sealed record HelperPayloadPlan(string[] Files, long Bytes, int TraversedEntries);
public static class UpdateHelperPayload
{
    public const int MaxFiles = 1000, MaxEntries = 4096;
    public const long MaxBytes = 1024L * 1024 * 1024;
    public static HelperPayloadPlan Inspect(string source, CancellationToken token = default)
    {
        UpdateFiles.NoLinks(source); var files = new List<string>(); var folders = new Queue<string>(); folders.Enqueue(source); int entries = 0; long bytes = 0;
        while (folders.TryDequeue(out string? folder))
            foreach (string entry in Directory.EnumerateFileSystemEntries(folder))
            {
                token.ThrowIfCancellationRequested(); UpdateFiles.NoLinks(entry);
                if (++entries > MaxEntries) throw new IOException("Application helper contains too many entries.");
                if (Directory.Exists(entry))
                {
                    if (UpdateFiles.SamePath(folder, source) && Path.GetFileName(entry).Equals("CollectorRuntime", StringComparison.OrdinalIgnoreCase)) continue;
                    folders.Enqueue(entry);
                }
                else
                {
                    files.Add(entry); bytes += new FileInfo(entry).Length;
                    if (files.Count > MaxFiles || bytes > MaxBytes) throw new IOException("Application helper payload exceeds the copy limit.");
                }
            }
        if (!File.Exists(Path.Combine(source, "NetStucked.exe"))) throw new IOException("Application executable is missing from the helper.");
        return new(files.ToArray(), bytes, entries);
    }
}

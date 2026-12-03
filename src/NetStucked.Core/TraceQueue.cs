using System.Net;
using System.Net.Sockets;

namespace NetStucked.Core;

public static class TraceQueue
{
    public const int Maximum = 4096;
    public static IReadOnlyList<TargetDefinition> Parse(string text)
    {
        var parsed = TargetInputParser.Parse(text, Maximum);
        if (!parsed.IsValid) throw new ArgumentException(string.Join(Environment.NewLine, parsed.Errors.Select(e => $"Line {e.Line}: {e.Message}")));
        if (parsed.Targets.Any(t => IPAddress.TryParse(t.Host, out var ip) && ip.AddressFamily != AddressFamily.InterNetwork))
            throw new ArgumentException("Traceroute queue supports IPv4 addresses or hostnames only.");
        return parsed.Targets;
    }

    // Fixed workers enumerate the bounded source; there is never a task per destination.
    public static Task RunAsync<T>(IReadOnlyList<T> jobs, int parallel, Func<T, CancellationToken, ValueTask> run, CancellationToken token)
    {
        if (jobs.Count is < 1 or > Maximum || parallel is < 1 or > 5) throw new ArgumentException("Choose 1–4096 destinations and 1–5 workers.");
        return Parallel.ForEachAsync(jobs, new ParallelOptions { MaxDegreeOfParallelism = parallel, CancellationToken = token }, run);
    }
}

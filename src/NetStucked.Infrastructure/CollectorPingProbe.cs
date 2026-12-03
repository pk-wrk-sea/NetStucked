using System.Net;
using System.Net.NetworkInformation;
using NetStucked.Core;

namespace NetStucked.Infrastructure;

public sealed class CollectorPingProbe : ICollectorPingProbe
{
    public async Task<double?> SendAsync(IPAddress address, CancellationToken token)
    {
        using var ping = new Ping();
        try
        {
            var reply = await ping.SendPingAsync(address, TimeSpan.FromSeconds(1), new byte[32], null, token).ConfigureAwait(false);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }
        catch (PingException) { return null; }
    }
}

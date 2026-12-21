using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using NetStucked.Core;
using Renci.SshNet;
using Renci.SshNet.Common;

namespace NetStucked.Infrastructure;

public sealed class RemoteProfileStore(UserSettingsStore settings)
{
    private string PathName => Path.Combine(settings.DirectoryPath, "remote-devices.json");
    public RemoteProfile[] Read()
    {
        if (!File.Exists(PathName)) return [];
        if (new FileInfo(PathName).Length > 512_000) throw new InvalidDataException();
        var profiles = JsonSerializer.Deserialize<RemoteProfile[]>(File.ReadAllBytes(PathName)) ?? throw new InvalidDataException();
        if (profiles.Length > 100 || profiles.Select(p => p.Id).Distinct().Count() != profiles.Length) throw new InvalidDataException();
        foreach (var item in profiles) item.Validate();
        return profiles;
    }

    public void Write(IEnumerable<RemoteProfile> items)
    {
        Directory.CreateDirectory(settings.DirectoryPath);
        var temp = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(items));
            File.Move(temp, PathName, true);
        }
        finally { File.Delete(temp); }
    }
    public static string Secret(RemoteProfile p) => "remote-" + Convert.ToHexString(
        System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes($"{p.Id:N}|{p.Address}|{p.Port}|{p.Username}")));
}

public sealed class RemoteSsh(ISecretVault vault) : IRemoteTransport
{
    public Task<IRemoteShell> ConnectAsync(RemoteProfile profile, CancellationToken token) =>
        Task.Run<IRemoteShell>(async () =>
        {
            profile.Validate();
            var password = vault.Read(RemoteProfileStore.Secret(profile));
            if (string.IsNullOrEmpty(password)) throw new InvalidOperationException("Edit this device and save the password again.");
            using var auth = new PasswordAuthenticationMethod(profile.Username, password);
            var info = new ConnectionInfo(profile.Address, profile.Port, profile.Username, auth)
            {
                Timeout = TimeSpan.FromSeconds(12),
                RetryAttempts = 1
            };
            var client = new SshClient(info) { KeepAliveInterval = TimeSpan.FromSeconds(20) };
            string? rejected = null;
            client.HostKeyReceived += (_, e) =>
            {
                string observed = e.HostKeyName + " SHA256:" + e.FingerPrintSHA256;
                e.CanTrust = profile.Fingerprint == observed;
                if (!e.CanTrust) rejected = observed;
            };
            try
            {
                await client.ConnectAsync(token);
                token.ThrowIfCancellationRequested();
                var stream = client.CreateShellStream("vt100", 300, 200, 0, 0, 8192);
                var shell = new CiscoShell(client, stream, profile);
                await shell.ReadPromptAsync(true, token);
                return shell;
            }
            catch (Exception ex)
            {
                client.Dispose();
                token.ThrowIfCancellationRequested();
                if (rejected != null)
                {
                    if (profile.Fingerprint.Length == 0) throw new UnknownRemoteKey(rejected);
                    throw new InvalidOperationException("SSH host key changed. Login blocked. Verify out of band before replacing this profile.");
                }
                throw new InvalidOperationException(ex is SshAuthenticationException
                    ? "SSH authentication failed. Check the saved username, password and AAA permissions."
                    : "SSH connection or Cisco prompt unavailable. Check the address, port and CLI access.");
            }
        }, token);

    private sealed class CiscoShell(SshClient client, ShellStream stream, RemoteProfile profile) : IRemoteShell
    {
        private string _prompt = "";
        public bool Connected => client.IsConnected && stream.CanWrite && stream.Length <= 65_536;

        internal async Task<string> ReadPromptAsync(bool initial, CancellationToken token)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(initial ? 12 : 55));
            var output = new StringBuilder();
            byte[] block = new byte[4096];
            try
            {
                while (true)
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    if (!Connected) throw new IOException("SSH session closed.");
                    if (!stream.DataAvailable) { await Task.Delay(40, timeout.Token); continue; }
                    int size = stream.Read(block, 0, block.Length);
                    if (size == 0) throw new IOException("SSH session closed.");
                    output.Append(Encoding.ASCII.GetString(block, 0, size));
                    if (output.Length > 65_536) throw new InvalidDataException("CLI output limit reached.");
                    if (stream.DataAvailable) continue;
                    var text = Regex.Replace(output.ToString(), @"\x1B\[[0-9;?]*[a-zA-Z]", "").ReplaceLineEndings("\n").Trim();
                    string last = text[(text.LastIndexOf('\n') + 1)..].Trim();
                    if (initial)
                    {
                        if (!Regex.IsMatch(last, @"\A[A-Za-z0-9_./:@-]{1,160}[>#]\z")) continue;
                        _prompt = last;
                    }
                    if (last != _prompt) continue;
                    var body = text[..^last.Length].Trim();
                    if (!initial && Regex.IsMatch(body, @"(?im)^\s*%|invalid command|authorization failed|permission denied|unknown command|incomplete command"))
                        throw new InvalidDataException("Cisco rejected the command. Check platform, CLI privileges, source and VRF.");
                    return body;
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            { throw new TimeoutException("Cisco command timed out. SSH closed without counting a measurement."); }
        }

        public Task<string> MeasureAsync(string target, bool trace, CancellationToken token) => Task.Run(async () =>
        {
            token.ThrowIfCancellationRequested();
            if (!Connected) throw new IOException();
            stream.Write(RemoteCli.Command(profile, target, trace) + "\r");
            stream.Flush();
            return await ReadPromptAsync(false, token);
        }, token);

        public ValueTask DisposeAsync() => new(Task.Run(() =>
        {
            try { stream.Dispose(); } finally { client.Dispose(); }
        }));
    }
}

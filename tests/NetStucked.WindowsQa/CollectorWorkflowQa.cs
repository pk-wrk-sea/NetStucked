using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Desktop.Views;
using NetStucked.Infrastructure;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private static int CheckHelperPayload(string[] args)
    {
        try
        {
            string output = Path.GetFullPath(args[1]), source = Path.GetFullPath(args[2]); Directory.CreateDirectory(output);
            Require(SHA256.HashData(File.ReadAllBytes(typeof(UpdateHelperPayload).Assembly.Location)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(Path.Combine(source, "NetStucked.Infrastructure.dll")))), "Helper gate executes the exact candidate production Infrastructure assembly");
            var plan = UpdateHelperPayload.Inspect(source); string destination = Path.Combine(output, "staged-" + Guid.NewGuid().ToString("N"));
            var copy = (Task)typeof(WindowsApplicationUpdateService).GetMethod("CopyHelperAsync", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [source, destination, CancellationToken.None])!;
            copy.GetAwaiter().GetResult();
            foreach (var file in plan.Files)
            {
                string copied = Path.Combine(destination, Path.GetRelativePath(source, file));
                if (!SHA256.HashData(File.ReadAllBytes(file)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(copied)))) throw new IOException("Helper staging bytes differ.");
            }
            Require(!Directory.Exists(Path.Combine(destination, "CollectorRuntime")), "Exact helper excludes root CollectorRuntime only");
            Require(Directory.GetFiles(destination, "*", SearchOption.AllDirectories).Length == plan.Files.Length, "Exact helper staging count matches production planner");
            File.WriteAllText(Path.Combine(output, "helper-payload.json"), JsonSerializer.Serialize(new { Source = source, FileCount = plan.Files.Length, plan.Bytes, plan.TraversedEntries, UpdateHelperPayload.MaxFiles, UpdateHelperPayload.MaxBytes, UpdateHelperPayload.MaxEntries, IsolatedStaging = destination, Passed = true }, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"PASS helper payload: {plan.Files.Length} files / {plan.Bytes} bytes / {plan.TraversedEntries} entries; exact isolated staging hashes verified; no Setup."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine("FAIL helper gate: " + ex); return 1; }
    }
    private static async Task RunCollectorWorkflowAsync(Application app, string output, string fixture, BindingErrors errors)
    {
        Directory.CreateDirectory(output);
        var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "CollectorRuntime", "python.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string arg in new[] { "-I", "-B", "-u", fixture }) start.ArgumentList.Add(arg);
        using var server = Process.Start(start)!; var stderr = server.StandardError.ReadToEndAsync(); using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try
        {
            using var ready = JsonDocument.Parse((await server.StandardOutput.ReadLineAsync(deadline.Token))!);
            int port = ready.RootElement.GetProperty("targets").EnumerateArray().Single(t => t.GetProperty("mode").GetString() == "xe").GetProperty("port").GetInt32();
            var store = new UserSettingsStore(Path.Combine(output, "isolated-user-data"));
            await using var services = App.ConfigureServices(store, new QaDialogs()); services.GetRequiredService<ThemeService>();
            var vm = services.GetRequiredService<MainViewModel>(); var window = services.GetRequiredService<MainWindow>();
            app.MainWindow = window; window.DataContext = vm; window.ShowActivated = false; window.Show(); vm.NavigateCommand.Execute("Config Collector"); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            try
            {
                var collector = vm.Collector; var flow = collector.Workflow; collector.Username1 = @"pttdigital\zwarakorn.se"; collector.OutputFolder = Path.Combine(output, "captures");
                string csv = Path.Combine(output, "source.csv"); await File.WriteAllTextAsync(csv, "Hostname / Label,IP Address,Profile,Port,Auth slot,Description\nCORE,127.0.0.1,Cisco IOS-XE," + port + ",AUTH1,Owned loopback only\nDUP-A,127.0.0.2,ios,22,AUTH1,duplicate\nDUP-B,127.0.0.2,nxos,2222,AUTH1,duplicate\nBAD,127.0.0.999,ios,22,AUTH1,invalid\nMISSING,127.0.0.3,,22,AUTH1,missing profile\n");
                string template = Path.Combine(output, "template.xlsx"); await flow.TemplateAsync(template); await flow.ImportAsync(csv);
                Require(flow.Rows.Count == 5 && flow.Rows.Count(r => r.DataState == "Error") == 4 && !flow.CanStart && !flow.CanPing, "Actual imported rows retain all duplicate/invalid rows and block collection");
                flow.SelectValidCommand.Execute(null); Require(flow.Rows.Count(r => r.Selected) == 1 && flow.CanPing, "Explicit Select valid excludes errors without deleting rows");
                await flow.VerifyPingAsync(); Require(flow.Rows[0].Ping is { Sent: 4, Received: 4, State: "Pass" } && flow.CanAuth && !flow.CanStart, "Actual native ICMP sends all four loopback pings before auth");
                var view = Descendants<ConfigCollectorView>((DependencyObject)window.Content).Single(); flow.Step = 1; await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var password = (PasswordBox)view.FindName("Password1"); password.Password = "fixture-password";
                Descendants<Button>(view).Single(b => Equals(b.Content, "Verify Auth")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(flow.IsBusy && password.Password.Length == 0, "Actual Verify Auth button immediately clears view password controls");
                var setup = Descendants<TabControl>(view).Single(t => AutomationProperties.GetName(t) == "Collector setup");
                Require(!((TabItem)setup.Items[2]).IsEnabled, "AUTH/options cannot be edited while verification owns its immutable snapshot");
                int prompts = 0;
                while (flow.IsBusy)
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    if (app.Windows.OfType<TerminalHostKeyDialog>().FirstOrDefault() is { } dialog)
                    {
                        await server.StandardInput.WriteLineAsync("stats"); using var before = JsonDocument.Parse((await server.StandardOutput.ReadLineAsync(deadline.Token))!);
                        Require(before.RootElement.GetProperty("auth").GetArrayLength() == 0, "Owned server sees no credentials before actual SSH trust dialog confirmation");
                        Descendants<Button>((DependencyObject)dialog.Content).Single(b => AutomationProperties.GetName(b) == "Accept and save SSH key").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); prompts++;
                    }
                    await Task.Delay(30, deadline.Token);
                }
                await server.StandardInput.WriteLineAsync("stats"); using var audit = JsonDocument.Parse((await server.StandardOutput.ReadLineAsync(deadline.Token))!);
                Require(prompts == 1 && flow.Rows[0].AuthState == "Pass" && flow.CanStart, "Actual bundled Python auth-only verification succeeds after explicit SSH trust");
                Require(audit.RootElement.GetProperty("commands").GetArrayLength() == 0 && audit.RootElement.GetProperty("auth").GetArrayLength() == 1, "Verify Auth performs one login and zero preparation/collection commands");
                Require(audit.RootElement.GetProperty("auth")[0].GetProperty("username").GetString() == @"pttdigital\zwarakorn.se", "Owned SSH server receives exact backslash/dot username bytes as decoded UTF-8");
                var freshAuth = flow.Rows[0].Auth!;
                flow.Rows[0].SetAuth(freshAuth with { CheckedAt = DateTimeOffset.UtcNow.AddMinutes(-6) });
                Require(!flow.CanStart, "Aged Auth evidence blocks Start even before the presentation timer ticks");
                flow.Rows[0].SetAuth(freshAuth);
                foreach (string theme in new[] { "Light", "Dark" }) { vm.Appearance.SelectedTheme = theme; Render(window, output, "Collector-preflight-" + theme, 1536, 1024, 1); Render(window, output, "Collector-preflight-narrow-" + theme, 1280, 800, 1); }
                vm.NavigateCommand.Execute("Live Ping"); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                vm.NavigateCommand.Execute("Config Collector"); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Require(!flow.CanStart && flow.Rows[0].Auth is null && flow.Rows[0].Ping is not null, "Navigation discards waiting credentials/Auth and preserves nonsecret Ping evidence");
                view = Descendants<ConfigCollectorView>((DependencyObject)window.Content).Single();
                password = (PasswordBox)view.FindName("Password1");
                flow.Step = 1; await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); password.Password = "fixture-password";
                Descendants<Button>(view).Single(b => Equals(b.Content, "Verify Auth")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Until(() => !flow.IsBusy); Require(flow.CanStart, "Explicit re-verification restores readiness after navigation");
                Descendants<Button>(view).Single(b => Equals(b.Content, "Start")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Until(() => !flow.IsBusy);
                Require(collector.State == CollectorBatchState.Completed && collector.Results.Count == 1 && flow.Rows[0].Collection?.State == CollectorDeviceState.Completed, "Actual gated Start authenticates again and saves one selected device only: " + collector.Message);
                string report = Path.Combine(output, "report.xlsx"); await flow.ReportAsync(report); var workbook = await CoverageImport.ReadAsync(report, deadline.Token);
                Require(workbook.Sheets.Length == 5 && workbook.Sheets.Skip(1).All(s => s.Rows.Length == 6), "Real five-sheet workbook preserves every source row, including skipped errors");
                await server.StandardInput.WriteLineAsync("stats"); string stats = (await server.StandardOutput.ReadLineAsync(deadline.Token))!; await File.WriteAllTextAsync(Path.Combine(output, "ssh-audit.json"), stats);
                using var after = JsonDocument.Parse(stats);
                Require(after.RootElement.GetProperty("auth").GetArrayLength() == 3 && after.RootElement.GetProperty("commands").GetArrayLength() > 0, "Collection creates a fresh bounded authenticated session after both explicit preflight checks");
                collector.Username1 = @"DOMAIN\new.user"; Require(!flow.CanStart && flow.Rows[0].Auth is null && flow.Rows[0].Ping is not null, "Editing username invalidates Auth but preserves actual Ping evidence");
                flow.PingCount = 10; Require(!flow.CanStart && flow.Rows.All(r => r.Ping is null), "Changing Ping count invalidates stale preflight evidence");
                Require(errors.Messages.Count == 0, "Actual Collector workflow has no binding errors: " + string.Join("; ", errors.Messages));
                await File.WriteAllTextAsync(Path.Combine(output, "result.txt"), "PASS: real WPF import/validation/native loopback Ping/explicit SSH trust/exact domain username/command-free auth-only Python verification/gated fresh-session collection/five-sheet report/invalidation. Owned software fixtures only; real Cisco/AAA, physical DPI and Setup NOT TESTED.");
            }
            finally { await vm.ShutdownAsync(); }
        }
        finally
        {
            if (!server.HasExited) { await server.StandardInput.WriteLineAsync("stop"); server.StandardInput.Close(); await server.WaitForExitAsync(); }
            await File.WriteAllTextAsync(Path.Combine(output, "fixture-stderr.txt"), await stderr);
        }
    }
}

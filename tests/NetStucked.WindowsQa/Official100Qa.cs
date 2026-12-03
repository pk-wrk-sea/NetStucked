using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using NetStucked.Core;
using NetStucked.Desktop;
using NetStucked.Desktop.Behaviors;
using NetStucked.Desktop.Services;
using NetStucked.Desktop.ViewModels;
using NetStucked.Infrastructure;

namespace NetStucked.WindowsQa;

internal static partial class Program
{
    private static int RunOfficial100(string[] args)
    {
        string output = Path.GetFullPath(args[1]); Directory.CreateDirectory(output);
        int seconds = args.Length > 2 ? int.Parse(args[2]) : 60;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var errors = new BindingErrors(); PresentationTraceSources.DataBindingSource.Listeners.Add(errors); PresentationTraceSources.DataBindingSource.Switch.Level=SourceLevels.Error;
        int exit=0;
        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try { await Official100Async(app,output,seconds); Require(errors.Messages.Count==0,"No active-page WPF binding errors: "+string.Join(";",errors.Messages.Take(3))); }
            catch(Exception ex) { exit=1; Console.Error.WriteLine(ex); }
            finally { app.Shutdown(); }
        });
        app.Run(); return exit;
    }
    private static async Task Official100Async(Application app,string output,int seconds)
    {
        var store=new UserSettingsStore(Path.Combine(output,"isolated-profile")); var dialogs=new QaDialogs { ConfirmGeneral=true };
        var fixture=new Scale100Probe();var tcpFixture=new OwnedScaleTcp();
        await using var provider=App.ConfigureServices(store,dialogs,services=>
        {
            services.AddSingleton<ITcpProbe>(tcpFixture);services.AddSingleton<IIcmpProbe>(fixture);services.AddSingleton<IDnsResolver,OwnedScaleDns>();services.AddSingleton<IDnsTestClient,OwnedScaleDnsTests>();
            services.AddSingleton<IMacVendorLookup,QaMacLookup>();services.AddSingleton<IReleaseSource>(new ReleaseFixture());
        });
        var vm=provider.GetRequiredService<MainViewModel>();var window=provider.GetRequiredService<MainWindow>();window.DataContext=vm;app.MainWindow=window;window.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var root=(FrameworkElement)window.Content;
        Require(!provider.GetRequiredService<Lazy<ConfigCollectorViewModel>>().IsValueCreated&&!provider.GetRequiredService<Lazy<IpsCoverageViewModel>>().IsValueCreated,"Retired Collector/CVE stay cold at startup");
        object previous=vm.CurrentPage;vm.NavigateCommand.Execute("Config Collector");vm.NavigateCommand.Execute("CVE Checker | IPS");
        Require(ReferenceEquals(previous,vm.CurrentPage),"Retired routes cannot be navigated");
        Require(!Descendants<RadioButton>(root).Any(b=>Equals(b.CommandParameter,"Config Collector")||Equals(b.CommandParameter,"CVE Checker | IPS")),"Retired menus are absent");
        vm.NavigateCommand.Execute("Dashboard");vm.Operations.Refresh(true);
        Require(fixture.Calls==0&&vm.Operations.RunningJobs==0,"Dashboard startup sends no probes and uses actual empty state");
        foreach(string theme in new[]{"Light","Dark"})
        {
            provider.GetRequiredService<ThemeService>().Apply(theme);
            foreach(int zoom in new[]{80,100,150})
            {
                vm.Appearance.UiZoomPercent=zoom;window.Width=800;window.Height=600;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);window.UpdateLayout();
                Require(root.ActualWidth>0&&WindowWorkArea.IsWithinWorkArea(window),$"{theme} UI {zoom}% remains inside monitor work area");
                await Capture100(window,output,$"Dashboard-{theme}-{zoom}",800,600);
            }
        }
        vm.Appearance.UiZoomPercent=100;vm.NavigateCommand.Execute("Settings");
        foreach(string preset in vm.Appearance.WindowPresets) { WindowWorkArea.ApplyPreset(window,preset);await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);Require(WindowWorkArea.IsWithinWorkArea(window),"Window preset fits work area: "+preset); }
        vm.Appearance.TableDensity="Compact";Require((double)app.Resources["TableRowHeight"]<30,"Compact table density changes row metrics");vm.Appearance.TableDensity="Comfortable";
        vm.Appearance.UiZoomPercent=150;window.Width=600;window.Height=440;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var copy=Descendants<Button>(root).Single(b=>Equals(b.Content,"Copy display info"));copy.BringIntoView();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(copy.IsVisible&&copy.TranslatePoint(new Point(),root).Y<root.ActualHeight,"Settings actions scroll into view at small window and 150% app zoom");
        await Capture100(window,output,"Settings-small-150",600,440);vm.Appearance.UiZoomPercent=100;
        vm.Port.TargetText="192.0.2.70 owned fixture";vm.Port.PortNumbers="443";
        await vm.Port.StartCommand.ExecuteAsync(null);
        await Until(()=>vm.Port.DiagnosticsSnapshot().Any(r=>r.Status=="Refused"));vm.Port.Refresh();
        vm.NavigateCommand.Execute("Dashboard");vm.Operations.Refresh(true);
        Require(vm.Operations.Attention.Any(r=>r.Tool=="Port Test"),"Dashboard shows an actual refused Port engine observation");
        tcpFixture.Refused=false;
        await Until(()=>vm.Port.DiagnosticsSnapshot().Any(r=>r.Status=="Connected"));
        Require(vm.Port.Rows.Single().Data.Status=="Refused","Hidden Port presentation stays frozen in the regression setup");
        vm.Operations.Refresh(true);Require(!vm.Operations.Attention.Any(r=>r.Tool=="Port Test"),"Dashboard removes a recovered Port endpoint while the Port page is hidden");
        await vm.Port.StopForUpdateAsync();
        string hosts=string.Join('\n',Enumerable.Range(0,4096).Select(i=>$"10.200.{i/256}.{i%256} fixture-{i}"));
        vm.Dns.UseSystemResolvers=false;vm.Dns.ResolverText="127.0.0.1";vm.Dns.TargetText=string.Join('\n',Enumerable.Range(0,4096).Select(i=>$"owned{i}.example"));
        await vm.Dns.StartCommand.ExecuteAsync(null);Require(vm.Dns.Results.Count==4096,"DNS renders all 4096 owned fixture results through bounded UI batches");
        vm.Mac.TargetText=string.Join('\n',Enumerable.Range(0,4096).Select(i=>$"00:11:22:{i>>16:X2}:{i>>8&255:X2}:{i&255:X2}"));
        await vm.Mac.StartCommand.ExecuteAsync(null);Require(vm.Mac.Results.Count==4096,"MAC renders all 4096 fixture results without external API calls");
        var queue=vm.TraceWorkspace.Queue;queue.TargetText=hosts;queue.Parallel=5;
        var queueRun=queue.StartCommand.ExecuteAsync(null);await Until(()=>queue.Rows.Count==4096&&queue.Rows.Any(r=>r.Status=="Destination replied"));
        var stopWatch=Stopwatch.StartNew();await queue.StopForUpdateAsync();await queueRun;
        Require(stopWatch.ElapsedMilliseconds<3000&&fixture.Active==0&&!queue.IsRunning&&queue.Rows.Any(r=>r.Status=="Not started"),"4096-destination queue cancels and drains; unstarted rows are explicit");
        queue.TargetText="192.0.2.1 fixture-one\n192.0.2.2 fixture-two";await queue.StartCommand.ExecuteAsync(null);
        Require(queue.Rows.All(r=>r.Hops.Count>0&&r.Status=="Destination replied"),"One-shot queue retains actual fixture hop evidence per destination");
        await queue.ExportCommand.ExecuteAsync(null);Require(dialogs.Exports.Last().Contains("192.0.2.2"),"Trace queue export includes destination and hop evidence");
        vm.NavigateCommand.Execute("Live Ping");vm.Ping.TargetText=hosts;
        window.Width=1280;window.Height=800;await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        await Task.Delay(230);Require(vm.Ping.StartCommand.CanExecute(null),"4096-target Ping validation completes after debounce");
        var admission=Stopwatch.StartNew();await vm.Ping.StartCommand.ExecuteAsync(null);
        long lastProgress=0;
        await Until(()=>{vm.Ping.Refresh();if(Environment.TickCount64-lastProgress>1000){lastProgress=Environment.TickCount64;Console.WriteLine($"Ping admission state={vm.Ping.State}, rows={vm.Ping.Rows.Count}, engine={vm.Ping.DiagnosticsSnapshot().Count}, sent={vm.Ping.Sent}, message={vm.Ping.Message}");}return vm.Ping.Rows.Count==4096;});
        double initialRowsMs=admission.Elapsed.TotalMilliseconds;Require(initialRowsMs<1000,"Initial 4096 Ping rows admitted in under one second without per-row collection events");
        await Task.Delay(1000);var grid=Descendants<DataGrid>(root).Single(g=>AutomationProperties.GetName(g)=="Realtime Results");
        int realizedRows=Descendants<DataGridRow>(grid).Count();
        Require(grid.IsVisible&&realizedRows is >0 and <200,"4096-row Ping grid realizes only the viewport");
        vm.Ping.SelectedRow=vm.Ping.Rows[2000];var retained=vm.Ping.SelectedRow;
        var gaps=new List<double>();long last=Stopwatch.GetTimestamp();var beat=new DispatcherTimer(TimeSpan.FromMilliseconds(16),DispatcherPriority.Input,(_,_)=>{long now=Stopwatch.GetTimestamp();gaps.Add(Stopwatch.GetElapsedTime(last,now).TotalMilliseconds);last=now;},Dispatcher.CurrentDispatcher);
        long memoryStart=Process.GetCurrentProcess().PrivateMemorySize64;beat.Start();
        var clock=Stopwatch.StartNew();while(clock.Elapsed.TotalSeconds<seconds) {await Task.Delay(500);if((int)clock.Elapsed.TotalSeconds%30==0)Console.WriteLine($"Scale soak {clock.Elapsed.TotalSeconds:0}s; sent={vm.Ping.Sent}; private={Process.GetCurrentProcess().PrivateMemorySize64}");}
        beat.Stop();vm.Ping.Refresh();Require(ReferenceEquals(retained,vm.Ping.SelectedRow),"Ping selection survives continuous updates at 4096 rows");
        var snapshots=vm.Ping.DiagnosticsSnapshot();Require(snapshots.All(r=>r.Sent>0),"Every one of 4096 targets receives a fair scheduled attempt");
        Require(snapshots.Any(r=>r.Received>0)&&snapshots.Any(r=>r.LossPercent>0),"Fixture success and missing-reply results stay distinct");
        await vm.Ping.StopCommand.ExecuteAsync(null);Require(fixture.Active==0&&fixture.Overlap==0,"Scale stop drains workers without same-target overlap");
        vm.NavigateCommand.Execute("Dashboard");vm.Operations.Refresh(true);Require(vm.Operations.Attention.Count>0,"Dashboard attention comes from completed observed probe results");await Capture100(window,output,"Dashboard-observed",1100,740);
        fixture.Native=true;vm.Ping.TargetText="127.0.0.1 Owned native loopback";await Task.Delay(230);await vm.Ping.StartCommand.ExecuteAsync(null);await Until(()=>{vm.Ping.Refresh();return vm.Ping.Rows.SingleOrDefault()?.Data.Received>0;});await vm.Ping.StopCommand.ExecuteAsync(null);
        Require(fixture.NativeCalls>0,"Actual Windows ICMP loopback succeeds separately from scale fixtures");
        vm.Trace.Target="127.0.0.1";await vm.Trace.StartCommand.ExecuteAsync(null);await Until(()=>vm.Trace.Engine.CompletedCycles>0);await vm.Trace.StopCommand.ExecuteAsync(null);
        Require(vm.Trace.Engine.Snapshot().Any(h=>h.Received>0),"Actual Windows loopback trace succeeds");
        tcpFixture.Native=true;
        using (var farm = new LoopbackTcpFarm(2))
        {
            SetPortFarm(vm.Port, farm.Targets);
            await vm.Port.StartCommand.ExecuteAsync(null);
            await Until(() => { vm.Port.Refresh(); return vm.Port.Rows.Count == 2 && vm.Port.Rows.All(r => r.Data.Connected > 0); });
            await vm.Port.StopCommand.ExecuteAsync(null);
            Require(vm.Port.Rows.All(r => r.Data.Connected > 0), "Actual TCP Port Test connects only to the owned loopback farm");
        }
        vm.Appearance.UiZoomPercent=120;await store.SaveAsync();Require(new UserSettingsStore(store.DirectoryPath).Preferences.UiZoomPercent==120,"UI zoom persists in isolated compatible preferences");
        var sorted=gaps.Order().ToArray();double p95=sorted.Length==0?0:sorted[(int)((sorted.Length-1)*0.95)];
        await File.WriteAllTextAsync(Path.Combine(output,"performance.json"),JsonSerializer.Serialize(new{Targets=4096,InitialRowsMs=initialRowsMs,VisibleRows=realizedRows,SoakSeconds=clock.Elapsed.TotalSeconds,HeartbeatP95Ms=p95,HeartbeatMaxMs=gaps.DefaultIfEmpty().Max(),PrivateBytesStart=memoryStart,PrivateBytesEnd=Process.GetCurrentProcess().PrivateMemorySize64,fixture.Maximum,fixture.Overlap,fixture.Calls,fixture.NativeCalls,FixtureScale=true,WorkingNetworkTested=false},new JsonSerializerOptions{WriteIndented=true}));
        Require(p95<100,"4096-target steady-load input heartbeat p95 below proposed 100 ms acceptance");
        await vm.ShutdownAsync();window.DataContext=null;window.Close();Console.WriteLine("Official 1.0.0 active workflow QA completed.");
    }
    private static async Task Capture100(Window window,string output,string name,int width,int height)
    {
        window.Width=width;window.Height=height;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);window.UpdateLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var root=(FrameworkElement)window.Content;
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth),(int)Math.Ceiling(root.ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var file=File.Create(Path.Combine(output,name+".png"));encoder.Save(file);
    }
    private sealed class OwnedScaleDns : IDnsResolver
    {
        public Task<IPAddress> ResolveAsync(string host,IpFamily family,CancellationToken token)=>Task.FromResult(IPAddress.TryParse(host,out var ip)?ip:IPAddress.Loopback);
        public Task<string?> ReverseAsync(IPAddress ip,CancellationToken token)=>Task.FromResult<string?>(null);
    }
    private sealed class OwnedScaleDnsTests : IDnsTestClient
    {
        public Task<DnsTestResult> QueryAsync(DnsTestRequest r,CancellationToken t)=>Task.FromResult(new DnsTestResult(DateTimeOffset.UtcNow,r.Name,r.Type.ToString(),r.Server.ToString(),"NOERROR",1,"Owned fixture",[],""));
    }
    private sealed class OwnedScaleTcp : ITcpProbe
    {
        public volatile bool Refused=true;public volatile bool Native;
        private readonly TcpPortProbe _native=new();
        public Task<TcpProbeResult> ConnectAsync(IPAddress address,int port,int timeout,int bytes,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if(!Native)return Task.FromResult(new TcpProbeResult(Refused?PortOutcome.Refused:PortOutcome.Connected,1,"Owned transition fixture"));
            if(!IPAddress.IsLoopback(address))throw new InvalidOperationException("Native TCP QA is loopback only");
            return _native.ConnectAsync(address,port,timeout,bytes,token);
        }
    }
    private sealed class Scale100Probe : IIcmpProbe
    {
        public bool Native;public int NativeCalls;public long Calls;public int Active,Maximum,Overlap;private readonly ConcurrentDictionary<string,int> _active=new();private readonly IcmpPingProbe _native=new();
        public Task<ProbeResult> SendAsync(IPAddress a,int timeout,int size,int ttl,CancellationToken token)=>Run(false,a,timeout,size,ttl,token);
        public Task<ProbeResult> SendTraceAsync(IPAddress a,int timeout,int size,int ttl,CancellationToken token)=>Run(true,a,timeout,size,ttl,token);
        private async Task<ProbeResult> Run(bool trace,IPAddress a,int timeout,int size,int ttl,CancellationToken token)
        {
            if(Native){if(!IPAddress.IsLoopback(a))throw new InvalidOperationException("Native QA is loopback only");Interlocked.Increment(ref NativeCalls);return await(trace?_native.SendTraceAsync(a,timeout,size,ttl,token):_native.SendAsync(a,timeout,size,ttl,token));}
            Interlocked.Increment(ref Calls);string key=$"{trace}:{a}:{ttl}";if(_active.AddOrUpdate(key,1,(_,v)=>v+1)>1)Interlocked.Increment(ref Overlap);int current=Interlocked.Increment(ref Active);int old;do{old=Maximum;if(old>=current)break;}while(Interlocked.CompareExchange(ref Maximum,current,old)!=old);
            try{await Task.Delay(2,token);return trace||a.GetAddressBytes()[3]%17!=0?new(IPStatus.Success,a,2,64):new(IPStatus.TimedOut,null,null);}
            finally{Interlocked.Decrement(ref Active);_active.AddOrUpdate(key,0,(_,v)=>v-1);}
        }
    }
}

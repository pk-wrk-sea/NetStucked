using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
    private static int RunTracerouteTheme(string[] args)
    {
        string output=Path.GetFullPath(args[1]);Directory.CreateDirectory(output);
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source=new Uri("pack://application:,,,/NetStucked;component/Resources/Theme.xaml") });
        var errors=new BindingErrors();PresentationTraceSources.DataBindingSource.Listeners.Add(errors);PresentationTraceSources.DataBindingSource.Switch.Level=SourceLevels.Error;
        int exit=0;
        _=app.Dispatcher.InvokeAsync(async ()=>
        {
            try
            {
                var store=new UserSettingsStore(Path.Combine(output,"isolated-profile"));
                await using var provider=App.ConfigureServices(store,new QaDialogs(),s=>s.AddSingleton<IReleaseSource>(new ReleaseFixture()));
                var vm=provider.GetRequiredService<MainViewModel>();var window=provider.GetRequiredService<MainWindow>();window.DataContext=vm;app.MainWindow=window;window.Show();
                await CheckTracerouteThemeAsync(window,vm,provider.GetRequiredService<ThemeService>(),output);
                vm.Trace.Target="127.0.0.1";await vm.Trace.StartCommand.ExecuteAsync(null);
                await Until(()=>{vm.Trace.Refresh();return vm.Trace.Engine.CompletedCycles>0&&vm.Trace.Rows.Any(r=>r.Data.Received>0);});
                await vm.Trace.PauseCommand.ExecuteAsync(null);Require(vm.Trace.State==SessionState.Paused,"Original trace can pause after actual loopback replies");
                await vm.Trace.PauseCommand.ExecuteAsync(null);Require(vm.Trace.State==SessionState.Running,"Original trace can resume");
                await Capture100(window,output,"Traceroute-Dark-live-loopback",1280,800);
                await vm.Trace.StopCommand.ExecuteAsync(null);Require(vm.Trace.State==SessionState.Stopped,"Original trace drains Stop");
                var primary=vm.TraceWorkspace.Sessions[0];
                while(vm.TraceWorkspace.Sessions.Count<5) { vm.Trace.Target="127.0.0.1";vm.TraceWorkspace.AddSessionCommand.Execute(null); }
                Require(!vm.TraceWorkspace.AddSessionCommand.CanExecute(null),"Original five-destination tab bound is preserved");
                await vm.TraceWorkspace.RemoveSessionCommand.ExecuteAsync(vm.TraceWorkspace.Sessions.Last());
                Require(vm.TraceWorkspace.Sessions.Count==4&&vm.TraceWorkspace.Sessions.Contains(primary),"Secondary destination closes without deleting the primary");
                await vm.ShutdownAsync();window.DataContext=null;window.Close();
                Require(errors.Messages.Count==0,"No Traceroute theme/removed-Queue binding errors: "+string.Join(";",errors.Messages.Take(3)));
            }
            catch(Exception ex) {exit=1;Console.Error.WriteLine(ex);}
            finally {app.Shutdown();}
        });
        app.Run();return exit;
    }
    private static async Task CheckTracerouteThemeAsync(MainWindow window,MainViewModel vm,ThemeService theme,string output)
    {
        vm.NavigateCommand.Execute("Traceroute");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var surface=Descendants<TracerouteWorkspaceView>(window).Single();
        Require(!Descendants<TabControl>(surface).Any(),"Traceroute has no Sessions/Queue mode wrapper");
        Require(!Descendants<Button>(surface).Any(b=>Equals(b.Content,"Start queue")||Equals(b.Content,"Load list")),"Queue actions are removed from Traceroute");
        foreach(string appearance in new[]{"Light","Dark"})
        {
            theme.Apply(appearance);
            foreach(var size in new[]{(1280,800),(900,600),(500,400)})
            {
                window.Width=size.Item1;window.Height=size.Item2;
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);window.UpdateLayout();
                Color expected=((SolidColorBrush)Application.Current.Resources["CanvasBrush"]).Color;
                Require(surface.Background is SolidColorBrush brush&&brush.Color==expected,$"Traceroute uses {appearance} canvas at {size.Item1}x{size.Item2}");
                if(appearance=="Dark")
                    Require(!Descendants<Border>(surface).Any(b=>b.IsVisible&&b.ActualWidth>150&&b.ActualHeight>40&&b.Background is SolidColorBrush fill&&fill.Color.A==255&&fill.Color.R>245&&fill.Color.G>245&&fill.Color.B>245),"Dark Traceroute has no large default white panel");
                await Capture100(window,output,$"Traceroute-{appearance}-{size.Item1}",size.Item1,size.Item2);
            }
        }
        window.Width=1280;window.Height=800;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Require(Descendants<DataGrid>(surface).Count(g=>g.IsVisible)==2,"Original hop results and event log are visible together");
        vm.NavigateCommand.Execute("Dashboard");vm.Operations.Refresh(true);
        Require(!Descendants<TextBlock>(window).Any(t=>t.IsVisible&&t.Text.Contains("Queued trace")),"Dashboard no longer advertises a removed trace queue");
        vm.NavigateCommand.Execute("Traceroute");
    }
}

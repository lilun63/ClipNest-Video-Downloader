using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Collections.Generic;
namespace ClipNest {
    static class UiTests {
        static void Snapshot(Client ui,string file,int w,int h) {
            FrameworkElement frame=ui.Get<Border>("Frame");
            frame.Measure(new Size(w,h));frame.Arrange(new Rect(0,0,w,h));frame.UpdateLayout();
            var visual=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            visual.Render(frame);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(visual));
            using(var stream=File.Create(file)) png.Save(stream);
        }
        static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); }
        static void WaitFor(Func<bool> success) {
            var frame=new DispatcherFrame();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
            var limit=DateTime.UtcNow.AddSeconds(8);
            timer.Tick+=delegate{if(success() || DateTime.UtcNow>limit)frame.Continue=false;};
            timer.Start();Dispatcher.PushFrame(frame);timer.Stop();
            if(!success())throw new TimeoutException("UI did not reach the expected setup state");
        }
        static void SetupFlow(string dir) {
            var previous=SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
            int launches=0,clients=0;
            try {
                var ui=new Client(true,(link,prefs,report,token)=>{
                    Interlocked.Increment(ref clients);
                    return new Outcome{MainFile="demo.mp4"};
                },(report,token)=>{
                    if(Interlocked.Increment(ref launches)>1)return;
                    report(new ToolSetup.Progress(ToolSetup.Fetching,"FFmpeg + FFprobe",90800000,187375566));
                    token.WaitHandle.WaitOne(15000);token.ThrowIfCancellationRequested();
                });
                ui.StartSetup();
                ui.Get<TextBox>("Input").Text="https://youtu.be/jNQXAC9IVRw";
                Click(ui.Get<Button>("Start"));
                WaitFor(()=>ui.Get<TextBlock>("SetupAmount").Text.Contains("48%"));
                Checks.Verify(clients==0 && ui.Get<TextBlock>("Count").Text=="1","queued during setup without early execution");
                Snapshot(ui,Path.Combine(dir,"setup.png"),960,786);
                ui.Get<ComboBox>("UiLanguage").SelectedIndex=1;
                Snapshot(ui,Path.Combine(dir,"setup-zh.png"),824,640);
                Checks.Verify(ui.Get<Button>("SetupAction").Content.ToString()=="取消","setup language and live progress");
                Click(ui.Get<Button>("SetupAction"));
                WaitFor(()=>ui.Get<Button>("SetupAction").Content.ToString()=="重試");
                Checks.Verify(clients==0 && ui.Get<TextBlock>("SetupDetail").Text.Contains("暫停"),"pause preserves queue");
                Click(ui.Get<Button>("SetupAction"));
                WaitFor(()=>ui.Get<TextBlock>("Status").Text=="就緒");
                Checks.Verify(launches==2 && clients==1 && ui.Get<Border>("Setup").Visibility==Visibility.Collapsed,"retry releases queue exactly once");
                ui.Get<ComboBox>("UiLanguage").SelectedIndex=0;
            } finally {SynchronizationContext.SetSynchronizationContext(previous);}
        }
        static void CheckFlow() {
            var calls=new List<string>();
            var previous=SynchronizationContext.Current;
            var dispatcher=Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            try {
                var ui=new Client(true,(link,opts,report,token)=>{
                    calls.Add(link.Platform+" "+opts.Height+" "+opts.Container);
                    report(new ProgressInfo{Title=link.Id,Percent=32,Text="test"});
                    if(link.YouTube) throw new InvalidDataException("mock failure");
                    return new Outcome{MainFile="test.mp4"};
                });
                ui.Get<ComboBox>("Quality").SelectedIndex=4;
                ui.Get<ComboBox>("Format").SelectedIndex=1;
                ui.Get<TextBox>("Input").Text="https://youtu.be/jNQXAC9IVRw BV12J41137hu";
                Click(ui.Get<Button>("Start"));
                ui.Get<ComboBox>("Quality").SelectedIndex=0;
                var frame=new DispatcherFrame();
                var limit=DateTime.UtcNow.AddSeconds(6);
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
                timer.Tick+=delegate{
                    if(ui.Get<TextBlock>("Status").Text=="Ready" || DateTime.UtcNow>limit) frame.Continue=false;
                };
                timer.Start();Dispatcher.PushFrame(frame);timer.Stop();
                Checks.Verify(calls.Count==2 && calls[0]=="YouTube 720 mkv" && calls[1]=="Bilibili 720 mkv","batch captures settings");
                Checks.Verify(ui.Get<TextBlock>("Summary").Text=="1 completed" && ui.Get<TextBlock>("Count").Text=="2","continue after failed job");
                Click(ui.Get<Button>("Clear"));
                Checks.Verify(ui.Get<Grid>("Empty").Visibility==Visibility.Visible,"queue returns to empty");
            } finally {SynchronizationContext.SetSynchronizationContext(previous);}
        }

        [DllImport("user32.dll")]static extern int GetWindowRgn(IntPtr hwnd,IntPtr hrgn);
        [DllImport("gdi32.dll")]static extern IntPtr CreateRectRgn(int left,int top,int right,int bottom);
        [DllImport("gdi32.dll")]static extern bool PtInRegion(IntPtr region,int x,int y);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
        public static void WindowSmoke() {
            var ui=new Client(true);
            ui.Window.ShowInTaskbar=false;
            ui.Window.ShowActivated=false;
            ui.Window.Opacity=0;
            ui.Window.Show();
            ui.Window.UpdateLayout();
            Checks.Verify(ui.Window.IsLoaded && ui.Get<TextBox>("Input").ActualWidth>100,"native WPF window");
            var region=CreateRectRgn(0,0,1,1);
            try {
                int type=GetWindowRgn(new WindowInteropHelper(ui.Window).Handle,region);
                Checks.Verify(type!=0 && !PtInRegion(region,0,0) && PtInRegion(region,30,30),"rounded native window region");
            } finally {DeleteObject(region);}
            ui.Window.Close();
        }
        public static void Render(string dir) {
            var ui=new Client(true);
            Snapshot(ui,Path.Combine(dir,"preview.png"),960,786);
            var lang=ui.Get<ComboBox>("UiLanguage");
            Checks.Verify(lang.SelectedItem.ToString()=="English" && ui.Window.Title=="ClipNest","English default");
            Checks.Verify(ui.Get<WrapPanel>("Sites").Children.Count==8 && ui.Get<StackPanel>("Experimental").Children.Count==2,"visible platform list");
            Checks.Verify(ui.Get<TextBlock>("GithubLabel").Text.Contains(Client.Owner) && Client.Profile=="https://github.com/"+Client.Owner,"GitHub profile");
            Click(ui.Get<Button>("Platforms"));
            Snapshot(ui,Path.Combine(dir,"sites.png"),960,786);
            Checks.Verify(ui.Get<StackPanel>("SupportedGuide").Children.Count==8 && !ui.Get<Grid>("Body").IsEnabled,"link guide");
            Click(ui.Get<Button>("GuideClose"));
            var kind=ui.Get<ComboBox>("Format");var quality=ui.Get<ComboBox>("Quality");
            var sub=ui.Get<ComboBox>("Subs");
            kind.SelectedIndex=2;
            Checks.Verify(quality.SelectedItem.ToString()=="192 kbps" && quality.IsEnabled,"MP3 default");
            quality.SelectedIndex=3;
            Snapshot(ui,Path.Combine(dir,"mp3.png"),960,786);
            kind.SelectedIndex=3;
            Checks.Verify(!quality.IsEnabled && quality.SelectedItem.ToString()=="No encoding","original mode");
            kind.SelectedIndex=4;
            Checks.Verify(sub.SelectedItem.ToString()=="English" && !quality.IsEnabled && ui.Get<CheckBox>("AutoSubs").IsEnabled,"subtitles only mode");
            sub.SelectedIndex=1;
            Snapshot(ui,Path.Combine(dir,"subtitles.png"),960,786);
            kind.SelectedIndex=2;
            Checks.Verify(quality.SelectedItem.ToString()=="320 kbps" && sub.SelectedIndex==0,"remember audio and media settings");
            kind.SelectedIndex=0;
            sub.SelectedIndex=1;
            Checks.Verify(quality.SelectedItem.ToString()=="Best available" && ui.Get<CheckBox>("AutoSubs").IsEnabled,"media with subtitles");
            ui.Get<TextBox>("Input").Text="https://unsupported.example/video";
            Click(ui.Get<Button>("Start"));
            Checks.Verify(ui.Get<TextBlock>("Warning").Visibility==Visibility.Visible,"inline error");
            Snapshot(ui,Path.Combine(dir,"invalid.png"),824,640);
            Checks.Verify(ui.Get<WrapPanel>("Sites").ActualHeight<35,"site names fit on compact screens");
            ui.Get<TextBox>("Input").Clear();
            var options=new Options{Height=1080,WithSubs=true};
            var a=ui.Add(new Entry(Link.One("BV12J41137hu"),options){Title="Film editing basics | From storyboard to screen",State=Phase.Running,
                Note="Downloading video   ·   63.4%   ·   4.80 MiB/s   ·   ETA 00:27",Percent=63.4,Resolution="1920 × 1080",Time="14:26"});
            ui.Add(new Entry(Link.One("https://youtu.be/jNQXAC9IVRw"),new Options{Container="mp3"}){State=Phase.Done,Title="A weekend walk through Taipei",Note="5.3 MiB",Time="03:50"});
            var wait=ui.Add(new Entry(Link.One("https://vimeo.com/123456789"),new Options{Container="srt",Language=3}){Title="Life on the coast"});
            Snapshot(ui,Path.Combine(dir,"queue.png"),960,786);
            Checks.Verify(a.Root.ActualWidth>500 && wait.Root.ActualHeight>50,"queue layout");
            lang.SelectedIndex=1;
            Snapshot(ui,Path.Combine(dir,"zh-TW.png"),960,786);
            Checks.Verify(ui.Window.Title=="拾影 ClipNest" && sub.SelectedIndex==1 && a.ActionButton.Content.ToString()=="取消" && ui.Get<TextBlock>("Count").Text=="3","live language switch keeps downloads");
            Checks.Verify(L.Notice(Engine.Explain("sign in")).Contains("登入"),"translated error");
            lang.SelectedIndex=0;
            Checks.Verify(a.ActionButton.Content.ToString()=="Cancel" && ui.Get<TextBlock>("Count").Text=="3","restore English");
            Click(wait.ActionButton);
            Checks.Verify(wait.Item.State==Phase.Cancelled,"cancel waiting");
            Click(ui.Get<Button>("Clear"));
            Checks.Verify(ui.Get<StackPanel>("Rows").Children.Count==1 && ui.Get<TextBlock>("Count").Text=="1","clear keeps active");
            CheckFlow();
            SetupFlow(dir);
        }
    }
}

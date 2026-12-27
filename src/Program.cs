using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shell;

[assembly:AssemblyTitle("ClipNest")]
[assembly:AssemblyProduct("ClipNest")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly:AssemblyVersion("1.3.0.0")]
[assembly:AssemblyFileVersion("1.3.0.0")]

namespace ClipNest {
    internal static class Program {
        [STAThread] public static void Main() {
            try {
                var app=new Application();
                var client=new Client(false);
                app.Run(client.Window);
            } catch(Exception e) {
                MessageBox.Show(L.T("Could not start ClipNest.")+"\n\n"+e.GetBaseException().Message,"ClipNest",MessageBoxButton.OK,MessageBoxImage.Error);
            }
        }
    }
    internal sealed class Client {
        const string AppName="ClipNest";
        internal const string Owner="lilun63";
        internal const string Profile="https://github.com/"+Owner;
        string warning;
        const int WindowRadius=18;
        readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClipNest","settings.json");
        readonly Options options;
        public readonly Window Window;
        readonly TextBox input;
        readonly ComboBox quality,format,subs;
        readonly CheckBox autoSubs;
        bool refreshing;
        readonly StackPanel rows;
        readonly List<QueueRow> queue=new List<QueueRow>();
        internal delegate Outcome Download(Link link, Options prefs, Action<ProgressInfo> report, CancellationToken token);
        readonly Download run;
        readonly bool previewMode;
        CancellationTokenSource current;
        CancellationTokenSource setup;
        bool toolsReady;
        ToolSetup.Progress setupProgress;
        string setupError;
        readonly Action<Action<ToolSetup.Progress>,CancellationToken> prepare;
        bool closing;
        internal T Get<T>(string name) where T:class { return (T)Window.FindName(name); }
        Button Btn(string name){return Get<Button>(name);}
        TextBlock Label(string name){return Get<TextBlock>(name);}
        static object Load(string name) {
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                return XamlReader.Load(s);
        }

        public Client(bool preview,Download downloader=null,Action<Action<ToolSetup.Progress>,CancellationToken> installer=null) {
            run=downloader??Engine.Run;
            previewMode=preview;
            toolsReady=preview && installer==null;
            prepare=installer??((report,token)=>ToolSetup.Ensure(Engine.Tools,report,token));
            string old=config;
            string previous=Path.Combine(Path.GetDirectoryName(config),"settings-v1.1.json");
            config=Path.Combine(Path.GetDirectoryName(config),"settings-v1.2.json");
            string source=File.Exists(config)?config:File.Exists(previous)?previous:old;
            options=preview?new Options():Options.Read(source);
            if(preview||!File.Exists(source))options.Language=3;
            Window=(Window)Load("Window.xaml");
            Icons.Load(Window);
            WindowChrome.SetWindowChrome(Window,new WindowChrome {
                CaptionHeight=57,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),
                CornerRadius=new CornerRadius(WindowRadius),UseAeroCaptionButtons=false
            });
            var area=SystemParameters.WorkArea;
            Window.MinHeight=Math.Min(Window.MinHeight,area.Height);
            Window.MinWidth=Math.Min(Window.MinWidth,area.Width);
            Window.Width=Math.Min(area.Width,Window.Width);
            Window.Height=Math.Min(area.Height,Window.Height);
            input=Get<TextBox>("Input");
            quality=Get<ComboBox>("Quality");format=Get<ComboBox>("Format");rows=Get<StackPanel>("Rows");
            subs=Get<ComboBox>("Subs");autoSubs=Get<CheckBox>("AutoSubs");
            var language=Get<ComboBox>("UiLanguage");
            language.ItemsSource=new[]{"English","繁體中文"};
            language.SelectedIndex=options.UiLanguage=="zh-TW"?1:0;
            Get<WrapPanel>("Sites").SizeChanged+=delegate{FitSites();};
            ApplyLanguage();
            language.SelectionChanged+=delegate {
                if(language.SelectedIndex<0)return;
                options.UiLanguage=language.SelectedIndex==1?"zh-TW":"en";
                ApplyLanguage();
                if(!previewMode)try{options.Save(config);}catch(IOException){}catch(UnauthorizedAccessException){}
            };
            quality.SelectionChanged+=delegate{
                if(refreshing||quality.SelectedIndex<0||!quality.IsEnabled)return;
                if(options.Audio)options.Bitrate=Options.Rates[quality.SelectedIndex];
                else options.Height=Options.Heights[quality.SelectedIndex];
            };
            format.SelectionChanged+=delegate{
                if(refreshing||format.SelectedIndex<0)return;
                options.Container=Options.Containers[format.SelectedIndex]; SetOutput();
            };
            subs.SelectionChanged+=delegate{
                if(refreshing||subs.SelectedIndex<0)return;
                if(!options.SubsOnly)options.WithSubs=subs.SelectedIndex>0;
                if(options.Captions)options.Language=subs.SelectedIndex-(options.SubsOnly?0:1);
                autoSubs.IsEnabled=options.Captions;
                autoSubs.IsChecked=options.Captions && options.AutoSubs;
                OutputHint();
            };
            autoSubs.Click+=delegate{options.AutoSubs=autoSubs.IsChecked==true;};
            Btn("Platforms").Click+=delegate{ShowGuide(true);};
            Btn("GuideClose").Click+=delegate{ShowGuide(false);};
            Btn("Github").Click+=delegate{
                try{Process.Start(new ProcessStartInfo(Profile){UseShellExecute=true});}
                catch(Exception){Warn("Could not open your browser.");}
            };
            SetFolder();
            Btn("Min").Click+=delegate{Window.WindowState=WindowState.Minimized;};
            Btn("Max").Click+=delegate{Window.WindowState=Window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;};
            Btn("Exit").Click+=delegate{Window.Close();};
            Window.StateChanged+=delegate{UpdateChrome();};
            Btn("Help").Click+=delegate{Help();};
            Btn("Browse").Click+=delegate{
                try {
                    string folder=FolderPicker.Pick(Window,options.Folder);
                    if(folder!=null){ options.Folder=folder; SetFolder(); Warn(null); }
                } catch(Exception){ Warn("Could not open the folder picker."); }
            };
            Btn("Open").Click+=delegate{Open(options.Folder,false);};
            Btn("Clear").Click+=delegate{foreach(var r in queue.Where(v=>!v.Item.Active).ToList()) Remove(r);};
            Btn("Start").Click+=delegate{Submit();};
            Btn("Paste").Click+=delegate{
                try {
                    string value=Clipboard.GetText();
                    if(String.IsNullOrWhiteSpace(value)) { Warn("Your clipboard is empty. Copy a video link first.");return; }
                    if(value.Length>16000) { Warn("The text is too long. Add links in smaller batches.");return; }
                    input.Text=SingleLine(value);input.Focus();input.CaretIndex=input.Text.Length;
                } catch(Exception) { Warn("Cannot read the clipboard. Try again later."); }
            };
            DataObject.AddPastingHandler(input,delegate(object sender,DataObjectPastingEventArgs e){
                if(!e.DataObject.GetDataPresent(DataFormats.UnicodeText)) return;
                string value=e.DataObject.GetData(DataFormats.UnicodeText) as string;
                if(value==null) return;
                e.CancelCommand();
                if(input.Text.Length-input.SelectionLength+value.Length>16000){Warn("The text is too long. Add links in smaller batches.");return;}
                int pos=input.SelectionStart; string clean=SingleLine(value);
                input.SelectedText=clean;input.CaretIndex=pos+clean.Length;input.SelectionLength=0;
            });
            input.TextChanged+=delegate{ Label("Hint").Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Collapsed;Warn(null); };
            Window.PreviewKeyDown+=delegate(object s, KeyEventArgs e){
                if(Get<Border>("Guide").Visibility==Visibility.Visible){
                    if(e.Key==Key.Escape){ShowGuide(false);e.Handled=true;}
                    return;
                }
                if(e.Key==Key.F1){Help();e.Handled=true;}
                if(e.Key==Key.L && Keyboard.Modifiers==ModifierKeys.Control){input.Focus();input.SelectAll();e.Handled=true;}
                if(e.Key==Key.Enter && input.IsKeyboardFocusWithin){ Submit();e.Handled=true; }
            };
            Btn("SetupAction").Click+=delegate {
                if(setup==null)StartSetup();
                else {Btn("SetupAction").IsEnabled=false;setup.Cancel();}
            };
            Window.Loaded+=delegate{input.Focus();if(!toolsReady)StartSetup();};
            Window.Closing+=OnClose;
            Refresh();
        }
        internal async void StartSetup() {
            if(setup!=null || closing || current!=null)return;
            toolsReady=false;setupError=null;setupProgress=new ToolSetup.Progress(ToolSetup.Checking);
            setup=new CancellationTokenSource();
            var source=setup;
            var token=source.Token;
            Refresh();
            try {
                await Task.Run(()=>prepare(p=>Window.Dispatcher.BeginInvoke(new Action(delegate{
                    if(setup!=source || token.IsCancellationRequested)return;
                    setupProgress=p;RenderSetup();
                })),token));
                token.ThrowIfCancellationRequested();
                toolsReady=true;
            } catch(Exception e) {
                setupError=token.IsCancellationRequested?"Setup paused. Retry to finish preparing ClipNest.":
                    e is InvalidDataException?ToolSetup.Invalid:e is WebException?ToolSetup.NetworkError:
                    e.Message==ToolSetup.Busy?ToolSetup.Busy:ToolSetup.StorageError;
            } finally {
                setup=null;source.Dispose();
                Refresh();
            }
            if(closing)Window.Close();
            else if(toolsReady)Pump();
        }
        void RenderSetup() {
            bool visible=!toolsReady && setupProgress!=null;
            Get<Border>("Setup").Visibility=visible?Visibility.Visible:Visibility.Collapsed;
            if(!visible)return;
            var p=setupProgress;
            var bar=Get<ProgressBar>("SetupProgress");
            bool active=setup!=null;
            string percent=p.Total>0?(100*p.Bytes/p.Total)+"%":"";
            Label("SetupTitle").Text=active?L.T(p.Operation)+(p.Name==""?"":"   ·   "+p.Name):L.T("Setup incomplete");
            Label("SetupAmount").Text=p.Total==0?"":String.Format("{0:0.0} / {1:0.0} MB   ·   {2}",p.Bytes/1e6,p.Total/1e6,percent);
            bar.Visibility=active?Visibility.Visible:Visibility.Collapsed;
            bar.IsIndeterminate=active && p.Total==0;
            bar.Value=p.Total==0?0:100.0*p.Bytes/p.Total;
            Label("SetupDetail").Text=L.T(setupError??"You can paste links now. Downloads will start automatically when setup finishes.");
            Btn("SetupAction").Content=L.T(active?"Cancel":"Retry");
            Btn("SetupAction").IsEnabled=!active || !setup.IsCancellationRequested;
        }
        static string SingleLine(string s){return s.Replace('\n',' ').Replace('\r',' ').Replace('\t',' ').Trim();}
        void UpdateChrome() {
            bool max=Window.WindowState==WindowState.Maximized;
            Btn("Max").Content=Icons.Get(Window,max?"ui-copy":"ui-square",15);
            Btn("Max").ToolTip=L.T(max?"Restore":"Maximize");
            var frame=Get<Border>("Frame");
            frame.Padding=max?SystemParameters.WindowResizeBorderThickness:new Thickness(0);
            frame.CornerRadius=new CornerRadius(max?0:WindowRadius);
            Get<Border>("Guide").CornerRadius=new CornerRadius(max?0:WindowRadius-1);
        }
        void FitSites(){
            var sites=Get<WrapPanel>("Sites");
            double gap=sites.ActualWidth>0 && sites.ActualWidth<676?6:15;
            foreach(FrameworkElement chip in sites.Children)chip.Margin=new Thickness(0,2,gap,2);
        }
        void ApplyLanguage(){
            L.Apply(Window,options.UiLanguage);
            UpdateChrome();
            refreshing=true;
            format.ItemsSource=new[]{"MP4 video","MKV video","MP3 audio","Original audio","Subtitles only"}.Select(L.T).ToArray();
            format.SelectedIndex=Array.IndexOf(Options.Containers,options.Container);
            SetOutput();
            var sites=Get<WrapPanel>("Sites");
            var beta=Get<StackPanel>("Experimental");
            var supportedGuide=Get<StackPanel>("SupportedGuide");
            var betaGuide=Get<StackPanel>("ExperimentalGuide");
            sites.Children.Clear();beta.Children.Clear();supportedGuide.Children.Clear();betaGuide.Children.Clear();
            foreach(Site site in Site.All) {
                (site.Experimental?beta.Children:sites.Children).Add(site.Label(Window));
                (site.Experimental?betaGuide:supportedGuide).Children.Add(site.GuideRow(Window));
            }
            FitSites();
            Label("GithubLabel").Text="GitHub  @"+Owner;
            Btn("Github").ToolTip=String.Format(L.T("Visit {0} on GitHub"),Owner)+"\n"+Profile;
            foreach(var row in queue)row.Render();
            Warn(warning);Refresh();
        }
        void ShowGuide(bool show) {
            Get<Grid>("Body").IsEnabled=!show;
            Get<Border>("Guide").Visibility=show?Visibility.Visible:Visibility.Collapsed;
            if(show)Btn("GuideClose").Focus();else Btn("Platforms").Focus();
        }
        void SetOutput() {
            refreshing=true;
            try {
                Label("QualityLabel").Text=L.T(options.SubsOnly?"File type":options.Audio?"Bitrate":"Quality");
                quality.IsEnabled=!options.SubsOnly&&!options.Original;
                quality.Opacity=quality.IsEnabled?1:0.78;
                if(!quality.IsEnabled){
                    quality.ItemsSource=new[]{options.SubsOnly?"SRT":L.T("No encoding")};quality.SelectedIndex=0;
                } else if(options.Audio){
                    quality.ItemsSource=Options.Rates.Select(v=>v+" kbps").ToArray();
                    quality.SelectedIndex=Array.IndexOf(Options.Rates,options.Bitrate);
                } else {
                    quality.ItemsSource=Options.Heights.Select(h=>h==0?L.T("Best available"):h+"p").ToArray();
                    quality.SelectedIndex=Array.IndexOf(Options.Heights,options.Height);
                }
                quality.ToolTip=L.T(options.Audio?"MP3 encoding cannot restore details lost in the source.":"Set the maximum video height.");
                subs.ItemsSource=(options.SubsOnly?Options.Languages:new[]{"Off"}.Concat(Options.Languages)).Select(L.T).ToArray();
                subs.SelectedIndex=options.SubsOnly?options.Language:options.WithSubs?options.Language+1:0;
                autoSubs.IsChecked=options.Captions && options.AutoSubs;autoSubs.IsEnabled=options.Captions;
                OutputHint();
            } finally {refreshing=false;}
        }
        void OutputHint() {
            Label("OutputInfo").Text=L.T(options.SubsOnly?"Save subtitles only":options.Original?"Copy audio without re-encoding":
                options.Audio?"MP3 uses lossy compression":"No video re-encoding")+
                (options.WithSubs&&!options.SubsOnly?"   ·   "+L.T("Separate SRT"):"");
        }
        void Help() {
            var text=L.IsChinese?
                "貼上影片連結後按 Enter 開始。每次最多 30 筆，可用空格或換行分隔。按 Ctrl+L 選取輸入欄。\n\n"+
                "按「連結格式」查看各網站支援的連結。每個網址只下載一支公開影片，未指定分 P 時取第一集。測試中的網站可能要求登入。\n\n"+
                "畫質為像素高度上限。影片只合併或更換封裝。原音訊直接複製平台音軌。MP3 可選 128 到 320 kbps，轉碼會有損失。\n\n"+
                "選擇字幕語言可另存 SRT。也可選「僅字幕 SRT」。自動字幕來自平台，程式不會辨識硬字幕或自行翻譯。\n\n"+
                "請遵守平台條款和著作權規定。程式不會讀取瀏覽器登入資料。":
                "Paste up to 30 video links separated by spaces or new lines. Press Enter to download or Ctrl+L to select the input field.\n\n"+
                "Open the link guide for examples. Each link downloads one public video. Bilibili defaults to the first part. Experimental sites may require sign-in.\n\n"+
                "Quality limits the video height. Videos and original audio are saved without re-encoding. MP3 uses lossy compression at 128 to 320 kbps.\n\n"+
                "Choose a subtitle language to save separate SRT files, or select Subtitles only. Auto captions come from the site. ClipNest does not translate or read text embedded in video frames.\n\n"+
                "Respect copyright and site terms. ClipNest does not read your browser sign-in data.";
            MessageBox.Show(Window,"ClipNest   1.3.0   ·   Windows x64\n\n"+text,AppName,MessageBoxButton.OK,MessageBoxImage.Information);
        }
        void SetFolder() {
            var label=Label("Folder");
            string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            label.Text=options.Folder.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase)?options.Folder.Substring(home.Length+1):options.Folder;
            label.ToolTip=options.Folder;
        }
        void Open(string target,bool select) {
            try {
                if(select && !File.Exists(target)){ Warn("File not found. It may have been moved or deleted.");return; }
                if(!select) Directory.CreateDirectory(target);
                Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                    (select?"/select,":"")+Engine.Quote(target)){UseShellExecute=false});
                Warn(null);
            } catch(Exception){Warn("Cannot open the folder. Check folder permissions.");}
        }
        void Warn(string message) {
            var label=Label("Warning");
            warning=message;
            label.Text=L.T(message)??"";
            label.Visibility=String.IsNullOrEmpty(message)?Visibility.Collapsed:Visibility.Visible;
        }
        void Refresh() {
            int total=queue.Count,active=queue.Count(v=>v.Item.Active),done=queue.Count(v=>v.Item.State==Phase.Done);
            Label("Count").Text=total.ToString();
            Get<Grid>("Empty").Visibility=total==0 && toolsReady?Visibility.Visible:Visibility.Collapsed;
            Btn("Clear").Visibility=active==total?Visibility.Collapsed:Visibility.Visible;
            Label("Summary").Text=total==0?"":(active>0?String.Format(L.T("{0} active"),active)+"   ·   ":"")+String.Format(L.T("{0} completed"),done);
            RenderSetup();
            Label("Status").Text=L.T(closing?"Stopping downloads…":!toolsReady?(setupError==null?ToolSetup.Fetching:"Setup incomplete"):active==0?"Ready":"Downloading")+
                (active>1&&!closing&&toolsReady?"   ·   "+String.Format(L.T("{0} waiting"),active-1):"");
            Get<Border>("Dot").Background=new SolidColorBrush(setupError!=null?Color.FromRgb(227,93,105):active==0 && toolsReady?Color.FromRgb(42,187,144):Color.FromRgb(112,77,223));
        }
        void Submit() {
            if(closing)return;
            try {
                var links=Link.Parse(input.Text);
                int added=0;
                foreach(var link in links) {
                    if(queue.Any(v=>v.Item.Active && v.Item.Source.Url==link.Url && v.Item.Prefs.SameOutput(options))) continue;
                    Add(new Entry(link,options));added++;
                }
                if(added==0) {Warn("This download is already in the queue.");return;}
                input.Clear();input.Focus(); Warn(null);
                Get<ScrollViewer>("Scroll").ScrollToEnd();
                Pump();
            } catch(FormatException ex) {Warn(ex.Message);}
        }
        internal QueueRow Add(Entry item) {
            var row=new QueueRow(Window,item);
            row.Remove.Click+=delegate{if(!item.Active)Remove(row);};
            row.ActionButton.Click+=delegate{
                switch(item.State) {
                    case Phase.Waiting: item.State=Phase.Cancelled;row.Render();Refresh();break;
                    case Phase.Running:
                        if(current!=null) {
                            item.Note="Canceling…"; row.Render();row.ActionButton.IsEnabled=false;current.Cancel();
                        }
                        break;
                    case Phase.Done:Open(item.FileName,true);break;
                    default:
                        if(queue.Any(v=>v.Item.Active && v.Item.Source.Url==item.Source.Url && v.Item.Prefs.SameOutput(options))){Warn("This download is already in the queue.");return;}
                        Remove(row); Add(new Entry(item.Source,options)); Warn(null); Pump(); break;
                }
            };
            queue.Add(row);rows.Children.Add(row.Root);Refresh();return row;
        }
        void Remove(QueueRow row){rows.Children.Remove(row.Root);queue.Remove(row);Refresh();}
        async void Pump() {
            if(current!=null||closing)return;
            if(!toolsReady)return;
            if(!previewMode && Engine.Missing()!=null){StartSetup();return;}
            QueueRow row;
            while(!closing && (row=queue.FirstOrDefault(v=>v.Item.State==Phase.Waiting))!=null) {
                var target=row;var item=target.Item;
                current=new CancellationTokenSource();var token=current.Token;
                item.State=Phase.Running;item.Note="Getting video details…";target.Render();Refresh();
                try {
                    Outcome result=await Task.Run(()=>run(item.Source,item.Prefs,progress=>{
                        Window.Dispatcher.BeginInvoke(new Action(delegate{
                            if(item.State!=Phase.Running || token.IsCancellationRequested)return;
                            item.Progress(progress);target.Render();
                        }));
                    },token));
                    item.State=Phase.Done;item.FileName=result.MainFile;
                    item.Note=String.Join("   ·   ",new[]{SizeLabel(item.FileName),result.Summary}.Where(x=>!String.IsNullOrWhiteSpace(x)));
                } catch(Exception ex) {
                    if(token.IsCancellationRequested) item.State=Phase.Cancelled;
                    else {
                        item.State=Phase.Failed;
                        if(ex is InvalidDataException)item.Note=ex.Message;
                        else if(ex is WebException)item.Note="Short link unavailable. Paste the full video URL.";
                        else if(ex is UnauthorizedAccessException)item.Note="Permission denied. Choose another folder.";
                        else if(ex is PathTooLongException)item.Note="Path too long. Choose a shorter folder path.";
                        else if(ex is IOException)item.Note="Cannot save the file. Check folder permissions and disk space.";
                        else item.Note="Cannot start the download. Check the installed tools.";
                    }
                } finally {
                    current.Dispose();current=null;target.Render();Refresh();
                }
            }
            if(closing)Window.Close();
        }
        static string SizeLabel(string path) {
            try {
                double mb=new FileInfo(path).Length/1048576.0;
                return mb<1?(mb*1024).ToString("0.0")+" KiB":mb>=1024?(mb/1024).ToString("0.00")+" GiB":mb.ToString("0.0")+" MiB";
            } catch(Exception){return "";}
        }
        void OnClose(object sender,CancelEventArgs e) {
            if(setup!=null) {
                e.Cancel=true;closing=true;Window.IsEnabled=false;Refresh();setup.Cancel();return;
            }
            if(current!=null) {
                e.Cancel=true;
                if(closing)return;
                if(MessageBox.Show(Window,L.T("Closing ClipNest cancels unfinished downloads. Close anyway?"),AppName,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                closing=true;
                if(current!=null){Window.IsEnabled=false;Refresh();current.Cancel();return;}
                e.Cancel=false;
            }
            if(!previewMode) try {options.Save(config);} catch(Exception) { }
        }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ClipNest {
    internal enum Phase { Waiting, Running, Done, Failed, Cancelled }

    internal sealed class Entry {
        public readonly Link Source;
        public readonly Options Prefs;
        public Phase State;
        public string Title,Resolution,Time,Note,FileName;
        public double Percent = -1;
        public bool Active { get { return State==Phase.Running || State==Phase.Waiting; } }
        public Entry(Link link,Options options) {
            Source=link; Prefs=options.Copy(); Title=link.Id;
        }
        public void Progress(ProgressInfo p) {
            if(!String.IsNullOrWhiteSpace(p.Title)) Title=p.Title;
            if(p.Resolution!=null) {Resolution=p.Resolution;Time=p.Time;}
            if(p.Text!=null) { Note=p.Text; Percent=p.Percent; }
        }
        public string Description {
            get {
                string size=Prefs.Audio||Prefs.SubsOnly||String.IsNullOrWhiteSpace(Resolution)?L.T(Prefs.Label):Resolution;
                string kind=Prefs.Original?L.T("Original audio"):Prefs.Container.ToUpperInvariant();
                if(!Prefs.SubsOnly && Prefs.Captions)kind+=" + "+L.T(Options.Languages[Prefs.Language])+" SRT";
                return String.Join("   ·   ",new[]{Source.Platform,kind,size,Time}.Where(x=>!String.IsNullOrEmpty(x)));
            }
        }
    }

    internal sealed class QueueRow {
        public readonly Entry Item;
        public readonly Grid Root = new Grid {Margin=new Thickness(0,0,0,1)};
        public readonly Button ActionButton=new Button{MinWidth=70,Margin=new Thickness(16,0,8,0),Padding=new Thickness(11,7,11,7), VerticalAlignment=VerticalAlignment.Center};
        public readonly Button Remove=new Button{Content="\uE711",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=12,Padding=new Thickness(8),VerticalAlignment=VerticalAlignment.Center};
        readonly TextBlock title=new TextBlock { FontWeight=FontWeights.SemiBold,FontSize=15 };
        readonly TextBlock detail=new TextBlock{FontSize=12,Margin=new Thickness(0,4,0,3)};
        readonly TextBlock status=new TextBlock{FontSize=12};
        readonly Border bar=new Border{Background=Brush("#EDEBF6"),Height=4,CornerRadius=new CornerRadius(2), Margin=new Thickness(0,8,0,0)};
        readonly Border fill=new Border{Background=Brush("#7354E7"),CornerRadius=new CornerRadius(2),HorizontalAlignment=HorizontalAlignment.Left};
        static SolidColorBrush Brush(string color) {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString(color);
            b.Freeze(); return b;
        }
        public QueueRow(Window win, Entry item) {
            Item=item;
            for (int i=0;i<4;i++) Root.ColumnDefinitions.Add(new ColumnDefinition{Width=i==1? new GridLength(1,GridUnitType.Star):GridLength.Auto});
            var site=Site.Find(item.Source.Platform);
            var badge=new Border{Width=48, Height=48, Margin=new Thickness(0,0,16,0),CornerRadius=new CornerRadius(13),
                Background=Brush(item.Source.YouTube?"#FFF1F2":item.Source.Platform=="Bilibili"?"#FDF0F6":"#F1EFFC"),
                Child=site.Icon(win,22)};
            Root.Children.Add(badge);
            var mid=new StackPanel{Margin=new Thickness(0,15,0,15)};
            Grid.SetColumn(mid,1); Root.Children.Add(mid);
            foreach(var t in new[]{title,detail,status}) {
                t.TextTrimming=TextTrimming.CharacterEllipsis;mid.Children.Add(t);
            }
            detail.Foreground=Brush("#747991"); bar.Child=fill;
            bar.SizeChanged+=delegate{ UpdateBar(); }; mid.Children.Add(bar);
            Grid.SetColumn(ActionButton,2); Root.Children.Add(ActionButton);
            Grid.SetColumn(Remove,3); Root.Children.Add(Remove);
            var line=new Border{Height=1,Background=Brush("#EFF0F7"),VerticalAlignment=VerticalAlignment.Bottom};
            Grid.SetColumnSpan(line,4);Root.Children.Add(line);
            Render();
        }
        void UpdateBar() { fill.Width=Math.Round(bar.ActualWidth*Math.Max(0,Math.Min(100,Item.Percent))/100); }
        public void Render() {
            title.Text=Item.Title; title.ToolTip=Item.Title+"\n"+Item.Source.Url;
            detail.Text=Item.Description; detail.ToolTip=Item.Prefs.Folder;
            Remove.ToolTip=L.T("Remove entry and keep the file");
            status.Text=L.Notice(Item.Note); status.Foreground=Brush("#7160C6");
            ActionButton.Background=Brush("#F1EEFF"); ActionButton.Foreground=Brush("#6342D3");
            ActionButton.Visibility=Visibility.Visible;
            ActionButton.Content=L.T("Cancel"); ActionButton.ToolTip=L.T("Cancel this download"); ActionButton.IsEnabled=!(Item.State==Phase.Running && Item.Note=="Canceling…");
            Remove.Visibility=Item.Active?Visibility.Hidden:Visibility.Visible;
            bar.Visibility=Item.State==Phase.Running && Item.Percent>=0?Visibility.Visible:Visibility.Collapsed;
            switch(Item.State) {
                case Phase.Waiting:status.Text=L.T("Queued");status.Foreground=Brush("#787B91");break;
                case Phase.Done:
                    status.Text=L.T("Completed")+(String.IsNullOrEmpty(Item.Note)?"":"   ·   "+L.Notice(Item.Note));
                    status.Foreground=Brush("#098666"); ActionButton.Content=L.T("Show file");ActionButton.ToolTip=Item.FileName;break;
                case Phase.Cancelled:
                    status.Text=L.T("Canceled");status.Foreground=Brush("#777D91");ActionButton.Content=L.T("Download again");ActionButton.ToolTip=L.T("Add to queue again");break;
                case Phase.Failed:
                    status.Foreground=Brush("#B73B51");ActionButton.Content=L.T("Retry");ActionButton.ToolTip=L.T("Retry with current settings");break;
            }
            status.ToolTip=status.Text; UpdateBar();
        }
    }
}

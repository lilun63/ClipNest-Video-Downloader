using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ClipNest {
    internal sealed class Site {
        public readonly string Name,Description,Domains;
        public readonly bool Experimental;
        public Site(string name,string description,string domains,bool test=false) {
            Name=name;Description=description;Domains=domains;Experimental=test;
        }
        public static readonly Site[] All={
            new Site("YouTube","Videos and Shorts","youtube.com/watch · /shorts · youtu.be"),
            new Site("Bilibili","Videos, BV or av IDs and individual parts","bilibili.com/video · b23.tv · ?p=2"),
            new Site("Instagram","Video posts and Reels","instagram.com/reel · /p · /tv"),
            new Site("Facebook","Videos and Reels","facebook.com/watch · /reel · fb.watch"),
            new Site("X","Posts with video","x.com · twitter.com · /status"),
            new Site("Twitch","Past broadcasts and clips","twitch.tv/videos · clips.twitch.tv"),
            new Site("Dailymotion","Videos","dailymotion.com/video · dai.ly"),
            new Site("Niconico","Videos","nicovideo.jp/watch · nico.ms"),
            new Site("TikTok","Videos and short links","tiktok.com/@…/video · vm.tiktok.com · vt.tiktok.com",true),
            new Site("Vimeo","Videos and player URLs","vimeo.com · player.vimeo.com",true)
        };
        public static Site Find(string name){return Array.Find(All,s=>s.Name==name);}
        public static SolidColorBrush Ink(string color) {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString(color);
            b.Freeze();return b;
        }
        public FrameworkElement Icon(Window win,double size) {
            var icon=Icons.Get(win,Name.ToLowerInvariant(),size);
            if(Name=="YouTube")icon.Width=size*1.18;
            return icon;
        }
        public FrameworkElement Label(Window win) {
            var chip=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,2,15,2),ToolTip=L.T(Description)+"\n"+Domains};
            chip.Children.Add(Icon(win,16));
            chip.Children.Add(new TextBlock{Text=Name,FontSize=12.5,FontWeight=FontWeights.SemiBold,Foreground=Ink("#44485F"),
                Margin=new Thickness(5,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            return chip;
        }
        public FrameworkElement GuideRow(Window win) {
            var grid=new Grid{Margin=new Thickness(0,5,0,5)};
            grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(143)});
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.Children.Add(Label(win));
            var stack=new StackPanel();
            stack.Children.Add(new TextBlock{Text=L.T(Description),FontSize=13,FontWeight=FontWeights.SemiBold});
            stack.Children.Add(new TextBlock{Text=Domains,FontSize=12,Foreground=Ink("#686D87"),TextWrapping=TextWrapping.Wrap});
            Grid.SetColumn(stack,1);grid.Children.Add(stack);
            return grid;
        }
    }
}

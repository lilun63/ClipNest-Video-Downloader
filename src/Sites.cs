using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ClipNest {
    internal sealed class Site {
        public readonly string Name,Description,Domains,Color,Symbol;
        public readonly bool Experimental;
        public Site(string name,string description,string domains,string color,string symbol,bool test=false) {
            Name=name;Description=description;Domains=domains;Color=color;Symbol=symbol;Experimental=test;
        }
        public static readonly Site[] All={
            new Site("YouTube","Videos and Shorts","youtube.com/watch · /shorts · youtu.be","#FF2038","▶"),
            new Site("Bilibili","Videos, BV or av IDs and individual parts","bilibili.com/video · b23.tv · ?p=2","#F06899","B"),
            new Site("Instagram","Video posts and Reels","instagram.com/reel · /p · /tv","#D14381","◎"),
            new Site("Facebook","Videos and Reels","facebook.com/watch · /reel · fb.watch","#2476ED","f"),
            new Site("X","Posts with video","x.com · twitter.com · /status","#222230","X"),
            new Site("Twitch","Past broadcasts and clips","twitch.tv/videos · clips.twitch.tv","#8342DF","T"),
            new Site("Dailymotion","Videos","dailymotion.com/video · dai.ly","#305CF0","d"),
            new Site("Niconico","Videos","nicovideo.jp/watch · nico.ms","#454659","n"),
            new Site("TikTok","Videos and short links","tiktok.com/@…/video · vm.tiktok.com · vt.tiktok.com","#232332","♪",true),
            new Site("Vimeo","Videos and player URLs","vimeo.com · player.vimeo.com","#158FBF","v",true)
        };
        public static Site Find(string name){return Array.Find(All,s=>s.Name==name);}
        public static SolidColorBrush Ink(string color) {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString(color);
            b.Freeze();return b;
        }
        public FrameworkElement Icon(Window win,double size) {
            if(Name=="Bilibili"||Name=="YouTube")
                return new Viewbox{Width=size*1.17,Height=size,Child=new ContentControl{ContentTemplate=(DataTemplate)win.FindResource(Name=="YouTube"?"YT":"Bili")}};
            var border=new Border{Width=18,Height=18,Background=Ink(Color),CornerRadius=new CornerRadius(Name=="Facebook"?9:5)};
            if(Name=="Instagram") {
                border.Background=new LinearGradientBrush(Colors.DarkOrange,Colors.MediumVioletRed,45);
                var grid=new Grid();
                grid.Children.Add(new Border{Margin=new Thickness(3),BorderBrush=Brushes.White,BorderThickness=new Thickness(1.4),CornerRadius=new CornerRadius(4)});
                grid.Children.Add(new System.Windows.Shapes.Ellipse{Height=6,Width=6,Stroke=Brushes.White,StrokeThickness=1.3});
                grid.Children.Add(new System.Windows.Shapes.Ellipse{Height=1.8,Width=1.8,Fill=Brushes.White,Margin=new Thickness(7,0,0,7)});
                border.Child=grid;
            } else {
                border.Child=new TextBlock{Text=Symbol,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,
                    VerticalAlignment=VerticalAlignment.Center,FontSize=Name=="Facebook"?16:13,FontWeight=FontWeights.Bold,
                    FontStyle=Name=="Vimeo"?FontStyles.Italic:FontStyles.Normal};
            }
            return new Viewbox{Width=size,Height=size,Child=border};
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

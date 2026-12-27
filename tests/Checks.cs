using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace ClipNest {
    internal class Checks {
        static int passed;
        internal static void Verify(bool condition,string name) {
            if(!condition) throw new Exception("Failed: "+name);
            Console.WriteLine("PASS "+name); passed++;
        }
        static void Bad(string url) {
            try { Link.Parse(url); }
            catch(FormatException) { Verify(true,"reject "+url);return; }
            throw new Exception("Must reject "+url);
        }
        static void Unit(string dir) {
            Verify(Link.One("https://m.bilibili.com/video/BV12J41137hu/?p=9&spm_id_from=abc").Url=="https://www.bilibili.com/video/BV12J41137hu?p=9","Bilibili multi-part");
            Verify(Link.Parse("BV12J41137hu")[0].Id=="BV12J41137hu · P1","raw BV");
            Verify(Link.Parse("av12345")[0].Id=="av12345 · P1","raw av");
            Verify(Link.Parse("【範例】 https://b23.tv/Wxe8pZ5。")[0].Short,"Bilibili short URL");
            Verify(Link.Parse("youtu.be/jNQXAC9IVRw?si=123")[0].Url=="https://www.youtube.com/watch?v=jNQXAC9IVRw","YouTube short URL");
            Verify(Link.Parse("https://youtube.com/shorts/jNQXAC9IVRw?list=PL123")[0].Id=="jNQXAC9IVRw","Shorts");
            Verify(Link.Parse("https://www.youtube.com/watch?v=jNQXAC9IVRw&list=123\nhttps://youtu.be/jNQXAC9IVRw BV12J41137hu").Count==2,"batch deduplication");
            Bad("https://youtu.be.example.net/jNQXAC9IVRw");
            Bad("https://youtube.com@evil.org/watch?v=jNQXAC9IVRw");
            Bad("https://example.org/?url=https://youtu.be/jNQXAC9IVRw");
            Bad("https://youtube.com/playlist?list=1");
            Bad("https://youtube.com/watch?v=1");
            Bad("https://bilibili.com/video/BV12J41137hu?p=-1");
            Bad("https://b23.tv/abc/test");
            Bad("file:///D:/tmp.mp4");
            Bad("   ");
            var sites=new Dictionary<string,string> {
                {"vimeo.com/123456789","Vimeo"},{"https://player.vimeo.com/video/123456789","Vimeo"},
                {"dai.ly/x84abc","Dailymotion"},{"www.dailymotion.com/video/x84abc_more","Dailymotion"},
                {"www.tiktok.com/@sample/video/7100222233334444555","TikTok"},{"https://vt.tiktok.com/ZT123456/","TikTok"},
                {"www.instagram.com/reel/abcDEF456_-/","Instagram"},{"instagram.com/p/abcDEF456_-?igsh=123","Instagram"},
                {"x.com/test_user/status/1234567890","X"},{"twitter.com/user/status/1234567890/video/1","X"},
                {"facebook.com/watch/?v=123456789","Facebook"},{"www.facebook.com/reel/123456789","Facebook"},
                {"twitch.tv/videos/12345678","Twitch"},{"clips.twitch.tv/DemoTestClip","Twitch"},
                {"www.nicovideo.jp/watch/sm1234567","Niconico"},{"nico.ms/sm1234567","Niconico"}
            };
            foreach(var pair in sites)Verify(Link.Parse(pair.Key).Single().Platform==pair.Value,pair.Key);
            Bad("https://www.tiktok.com/@testuser");
            Bad("https://instagram.com/explore");
            Bad("https://www.facebook.com/groups/1234");
            Bad("https://vimeo.com.evil.org/123456");
            Bad("https://twitch.tv/testchannel");
            Verify(ProgressInfo.Read("CN_TITLE|\"\\u4e2d文\\\" A|B\"").Title=="中文\" A|B","escaped UTF-8 title");
            var p=ProgressInfo.Read("CN_UP|downloading|none| 45.8%| 4.1MiB/s|00:38");
            Verify(p.Text.Contains("audio") && p.Percent==45.8 && p.Text.Contains("00:38"),"progress");
            Verify(ProgressInfo.Read("CN_UP|downloading|av1| NA |NA|NA").Percent<0,"unknown total");
            Verify(Engine.Explain("ERROR: Sign in to confirm").Contains("sign-in"),"sign-in message");
            Verify(Engine.Quote("D:\\My Videos\\")=="\"D:\\My Videos\\\\\"","Windows trailing backslash");
            Verify(Engine.Missing()==null,"external tools");
            var opts=new Options{Folder=dir,Height=720,Container="mkv"};
            var args=Engine.Args(opts,dir);
            Verify(args[args.IndexOf("--format")+1].Split('/').All(v=>v.Contains("[height<=720]")),"all format fallbacks capped");
            var caps=new Options{Container="srt",AutoSubs=false,Language=3};
            var capArgs=Engine.Args(caps,dir);
            Verify(capArgs.Contains("--skip-download") && capArgs.Contains("--no-write-auto-subs") && !capArgs.Contains("--extract-audio"),"subtitle-only options");
            var source=new Options{Container="original"};
            Verify(!Engine.Args(source,dir).Contains("--extract-audio")&&!source.SameOutput(opts),"no lossy fallback for original audio");
            opts.Language=2;opts.WithSubs=true;opts.Bitrate=320;opts.AutoSubs=false;
            Verify(opts.UiLanguage=="en","English setting by default");
            opts.UiLanguage="zh-TW";
            string cfg=Path.Combine(dir,"prefs.json"); opts.Save(cfg);
            var saved=Options.Read(cfg);
            Verify(saved.Height==720 && saved.Container=="mkv" && saved.Folder==dir,"settings");
            Verify(saved.UiLanguage=="zh-TW","language setting persists");
            Verify(saved.WithSubs && saved.Language==2 && !saved.AutoSubs && saved.Bitrate==320,"caption and bitrate settings");
            string sandbox=Path.Combine(dir,Guid.NewGuid().ToString("N"));
            string duplicate=Path.Combine(sandbox,"existing.mp4"),sub=Path.Combine(sandbox,"sub");
            Directory.CreateDirectory(sub);
            File.WriteAllText(duplicate,"A"); File.WriteAllText(Path.Combine(sub,"existing.mp4"),"B");
            string copy=Engine.MoveUnique(Path.Combine(sub,"existing.mp4"),sandbox);
            Verify(File.ReadAllText(duplicate)=="A" && copy.EndsWith("existing (2).mp4") && File.ReadAllText(copy)=="B","no overwrite");
            File.Delete(copy);File.Delete(duplicate);Directory.Delete(sub);Directory.Delete(sandbox);
        }
        static void Media(string dir,string url) {
            var opt=new Options{Folder=dir, Height=720};
            var info=new List<ProgressInfo>();
            Action<ProgressInfo> update = p=>{ lock(info) info.Add(p); Console.WriteLine(p.Title??p.Resolution??p.Text); };
            string mp4=Engine.Execute(url,opt,update,CancellationToken.None).MainFile;
            Verify(File.Exists(mp4)&&mp4.EndsWith(".mp4"), "MP4 "+mp4);
            Verify(info.Any(v=>v.Title!=null) && info.Any(v=>v.Resolution!=null) && info.Any(v=>v.Percent>=0),"yt-dlp parse");
            opt.Container="mkv"; opt.Height=0;
            string mkv=Engine.Execute(url,opt,update,CancellationToken.None).MainFile;
            Verify(File.Exists(mkv)&&mkv.EndsWith(".mkv"),"MKV "+mkv);
            var audio=new Options{Folder=dir,Container="mp3"};
            string mp3=Engine.Execute(url,audio,update,CancellationToken.None).MainFile;
            Verify(File.Exists(mp3)&&mp3.EndsWith(".mp3"),"MP3 extraction");
            audio.Container="original";
            string original=Engine.Execute(url,audio,update,CancellationToken.None).MainFile;
            Verify(File.Exists(original)&&original.EndsWith(".m4a"),"AAC copy");
            string subFolder=Path.Combine(dir,"subs");
            string captioned=url.Replace("fixture.mpd","captions.mpd");
            var sub=new Options{Folder=subFolder,Container="srt",Language=1,AutoSubs=false};
            var subResult=Engine.Execute(captioned,sub,update,CancellationToken.None);
            Verify(subResult.SubtitleCount==1 && subResult.MainFile.EndsWith(".zh-Hant.srt") && Directory.GetFiles(subFolder).Length==1,"subtitles only");
            string contents=File.ReadAllText(subResult.MainFile);
            Verify(contents.Contains("00:00:00,250 --> 00:00:02,000") && contents.Contains("測試 zh-Hant"),"SRT timing and UTF-8 text");
            sub.Language=0;sub.WithSubs=true;sub.Container="mp4";sub.AutoSubs=true;
            var both=Engine.Execute(captioned,sub,update,CancellationToken.None);
            Verify(both.SubtitleCount==2 && both.MainFile.EndsWith(" (2).mp4") && File.Exists(Path.ChangeExtension(both.MainFile,"zh-Hans.srt")) &&
                File.Exists(Path.ChangeExtension(both.MainFile,"zh-Hant.srt")),"media and matching subtitle suffix");
            sub.Language=4;
            var absent=Engine.Execute(url,sub,update,CancellationToken.None);
            Verify(absent.SubtitleCount==0 && !String.IsNullOrEmpty(absent.Warning) && File.Exists(absent.MainFile),"preserve media without requested subtitles");
            sub.Container="srt";
            bool unavailable=false;
            try {Engine.Execute(url,sub,update,CancellationToken.None);}
            catch(InvalidDataException e){unavailable=e.Message.Contains("subtitles");}
            Verify(unavailable,"report missing subtitles");
            using(var cts=new CancellationTokenSource()) {
                bool canceled=false;
                try { Engine.Execute(url,opt,p=>{if(p.Title!=null) cts.Cancel();},cts.Token); }
                catch(OperationCanceledException){ canceled=true; }
                Verify(canceled && Directory.GetDirectories(dir,".cn-*").Length==0 && Directory.GetFiles(dir,"*.mkv").Length==1,"cancel and clean");
            }
        }
        static void Probe(string input,string folder,int height) {
            var link=Link.Parse(input).Single();
            var args=Engine.Args(new Options {Height=height},folder);
            args.Remove("--no-simulate");
            args.AddRange(new[]{"--simulate","--print","CN_PROBE|%(extractor)s|%(id)s|%(height)s|%(format_id)s","--",link.Url});
            var start=new ProcessStartInfo(Path.Combine(Engine.Tools,"yt-dlp.exe"),String.Join(" ",args.Select(Engine.Quote))){
                WorkingDirectory=Engine.Tools,UseShellExecute=false,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8
            };
            using(var proc=Process.Start(start)){
                string output=proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                Console.WriteLine(output);
                var lines=output.Split('\n').Where(l=>l.StartsWith("CN_PROBE|")).ToArray();
                Verify(proc.ExitCode==0 && lines.Length==1, link.Platform+" single video");
                var fields=lines[0].Split('|');
                int actual=Int32.Parse(fields[3]);
                Verify(actual>0 && actual<=height && fields[1].Equals(link.Platform,StringComparison.OrdinalIgnoreCase),link.Platform+" resolution");
            }
        }
        [STAThread]
        public static int Main(string[] args) {
            try {
                string dir=Path.GetFullPath(args[0]);
                Directory.CreateDirectory(dir);
                string cache=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"cache");
                ToolSetup.Fetch fetch=null;
                if(ToolSetup.Packages.All(p=>File.Exists(Path.Combine(cache,p.Cache))))
                    fetch=(p,target,report,token)=>File.Copy(Path.Combine(cache,p.Cache),target,true);
                ToolSetup.Ensure(Engine.Tools,p=>{},CancellationToken.None,fetch);
                if(args.Length==1)SetupTests.Run(dir);
                Unit(dir);
                if(args.Length>1 && args[1].StartsWith("http://127.0.0.1:")) Media(dir,args[1]);
                if(args.Length>1 && args[1]=="online") {
                    Probe("BV12J41137hu",dir,720);
                    Probe("https://youtu.be/jNQXAC9IVRw?si=test",dir,360);
                }
#if UI
                UiTests.Render(dir);
                if(args.Length>1 && args[1]=="window") UiTests.WindowSmoke();
#endif
                Console.WriteLine("{0} tests passed",passed);
                return 0;
            } catch(Exception e) { Console.Error.WriteLine(e);return 1; }
        }
    }
}

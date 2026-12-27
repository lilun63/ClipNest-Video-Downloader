using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ClipNest {
    internal sealed class Link {
        public string Url, Id;
        public bool Short;
        public string Platform="Bilibili";
        public bool YouTube { get { return Platform=="YouTube"; } }
        static readonly Regex Words = new Regex(@"(?<![A-Za-z0-9_./:@-])(?:https?://[^\s<>""“”]+|(?:[\w-]+\.)*(?:youtube\.com|youtube-nocookie\.com|bilibili\.com|youtu\.be|b23\.tv|vimeo\.com|dailymotion\.com|dai\.ly|instagram\.com|tiktok\.com|x\.com|twitter\.com|facebook\.com|fb\.watch|twitch\.tv|nicovideo\.jp|nico\.ms)/[^\s<>""“”]+|BV[A-Za-z0-9]{10}\b|av[0-9]{1,19}\b)",RegexOptions.IgnoreCase);
        static readonly char[] Punctuation = "」】》）、。！？”’…，；),;.!?]".ToCharArray();

        public static List<Link> Parse(string input) {
            if (String.IsNullOrWhiteSpace(input)) throw new FormatException("Paste a video link first.");
            if (input.Length > 16000) throw new FormatException("The text is too long. Add links in smaller batches.");
            var results = new List<Link>();
            foreach (Match m in Words.Matches(input)) {
                string word = m.Value.TrimEnd(Punctuation);
                Link link = One(word);
                if (link == null) throw new FormatException("Unrecognized link. Paste a single video URL from one of the sites below.");
                if (!results.Any(v => v.Url == link.Url)) results.Add(link);
                if (results.Count > 30) throw new FormatException("Add up to 30 videos at a time.");
            }
            if (results.Count == 0) throw new FormatException("No video found. Paste a link or a BV or av ID.");
            return results;
        }

        public static Link One(string raw) {
            if (String.IsNullOrEmpty(raw) || raw.Length > 4096 || raw.Contains("\\")) return null;
            if (Regex.IsMatch(raw, @"^(?:BV[A-Za-z0-9]{10}|av[0-9]{1,19})$", RegexOptions.IgnoreCase))
                raw = "www.bilibili.com/video/" + raw;
            if (!raw.Contains("://")) raw = "https://" + raw;
            Uri u;
            if (!Uri.TryCreate(raw, UriKind.Absolute, out u) || !u.IsDefaultPort || u.UserInfo.Length > 0
                || (u.Scheme != "https" && u.Scheme != "http")) return null;
            string host = u.IdnHost.ToLowerInvariant(), path = u.AbsolutePath.TrimEnd('/');
            var query = System.Web.HttpUtility.ParseQueryString(u.Query);
            if (host == "b23.tv") {
                if (!Regex.IsMatch(path, "^/[a-zA-Z0-9_-]{1,48}$")) return null;
                return new Link { Short=true, Url="https://b23.tv"+path, Id="b23.tv"+path };
            }
            if (host == "www.bilibili.com" || host == "bilibili.com" || host == "m.bilibili.com") {
                Match m = Regex.Match(path, "^/video/(BV[A-Za-z0-9]{10}|av[0-9]{1,19})$", RegexOptions.IgnoreCase);
                if (!m.Success) return null;
                string id = m.Groups[1].Value;
                id = (id.StartsWith("bv",StringComparison.OrdinalIgnoreCase) ? "BV" : "av") + id.Substring(2);
                string p = query["p"] ?? "1";
                if (!Regex.IsMatch(p, @"\A[1-9][0-9]{0,5}\z")) return null;
                return new Link { Url="https://www.bilibili.com/video/"+id+"?p="+p, Id=id+" · P"+p };
            }
            string video;
            if (host == "youtu.be" || host == "www.youtu.be") video = path.TrimStart('/');
            else if (new[]{"youtube.com","www.youtube.com","m.youtube.com","music.youtube.com","www.youtube-nocookie.com"}.Contains(host)) {
                if (path == "/watch") video = query["v"];
                else video = Regex.Match(path, @"^/(?:shorts|live|embed)/([A-Za-z0-9_-]{11})$").Groups[1].Value;
            } else return Other(host,path,query["v"]);
            if (String.IsNullOrEmpty(video) || !Regex.IsMatch(video, @"\A[A-Za-z0-9_-]{11}\z")) return null;
            return new Link{ Platform="YouTube", Url="https://www.youtube.com/watch?v="+video, Id=video };
        }
        static Link Make(string platform,string address,string id,bool shortened=false) {
            return new Link{Platform=platform,Url="https://"+address,Id=id,Short=shortened};
        }
        static Link Other(string host,string path,string queryId) {
            if(host.StartsWith("www.",StringComparison.Ordinal))host=host.Substring(4);
            Match m;
            switch(host) {
                case "vimeo.com":case "player.vimeo.com":
                    m=Regex.Match(path,@"^/(?:video/|channels/[\w-]+/)?([0-9]{1,14})$");
                    if(m.Success)return Make("Vimeo",(host=="player.vimeo.com"?"player.vimeo.com/video/":"vimeo.com/")+m.Groups[1].Value,m.Groups[1].Value);
                    break;
                case "dai.ly":case "dailymotion.com":
                    m=Regex.Match(path,host=="dai.ly"?@"^/([A-Za-z0-9]{3,24})$":@"^/(?:embed/)?video/([A-Za-z0-9]{3,24})(?:_[^/]*)?$");
                    if(m.Success)return Make("Dailymotion","www.dailymotion.com/video/"+m.Groups[1].Value,m.Groups[1].Value);
                    break;
                case "vm.tiktok.com":case "vt.tiktok.com":case "tiktok.com":case "m.tiktok.com":
                    if(Regex.IsMatch(path,host=="tiktok.com"?@"^/t/[\w-]{3,40}$":@"^/[\w-]{3,40}$"))
                        return Make("TikTok",(host=="tiktok.com"?"www.":"")+host+path+"/",path.Trim('/'),true);
                    m=Regex.Match(path,@"^/@[A-Za-z0-9_.-]{1,50}/video/([0-9]{5,24})$");
                    if(m.Success)return Make("TikTok","www.tiktok.com"+path,m.Groups[1].Value);
                    break;
                case "instagram.com":
                    m=Regex.Match(path,@"^/(?:[A-Za-z0-9_.]{1,40}/)?(reels?|p|tv)/([a-zA-Z0-9_-]{4,32})$");
                    if(m.Success)return Make("Instagram","www.instagram.com/"+m.Groups[1].Value.Replace("reels","reel")+"/"+m.Groups[2].Value+"/",m.Groups[2].Value);
                    break;
                case "twitter.com":case "mobile.twitter.com":case "x.com":case "mobile.x.com":
                    m=Regex.Match(path,@"^/(?:[A-Za-z0-9_]{1,20}|i/web)/status/([0-9]{1,24})(?:/video/[1-4])?$");
                    if(m.Success)return Make("X","x.com"+path,m.Groups[1].Value);
                    break;
                case "fb.watch":
                    if(Regex.IsMatch(path,@"^/[A-Za-z0-9_-]{3,36}$"))return Make("Facebook","fb.watch"+path+"/",path.Trim('/'),true);
                    break;
                case "facebook.com":case "m.facebook.com":
                    if((path=="/watch"||path=="/video.php") && Regex.IsMatch(queryId??"", "^[0-9]{1,24}$"))
                        return Make("Facebook","www.facebook.com/watch/?v="+queryId,queryId);
                    m=Regex.Match(path,@"^/(?:reel|[A-Za-z0-9_.-]{1,80}/videos)/([0-9]{1,24})$");
                    if(m.Success)return Make("Facebook","www.facebook.com"+path+"/",m.Groups[1].Value);
                    break;
                case "twitch.tv":case "clips.twitch.tv":
                    if(host=="twitch.tv" && Regex.IsMatch(path,@"^/videos/[0-9]{1,24}$"))
                        return Make("Twitch","www.twitch.tv"+path,path.Substring(8));
                    m=Regex.Match(path,host=="clips.twitch.tv"?@"^/([A-Za-z0-9_-]{3,128})$":@"^/[A-Za-z0-9_]+/clip/([A-Za-z0-9_-]{3,128})$");
                    if(m.Success)return Make("Twitch","clips.twitch.tv/"+m.Groups[1].Value,m.Groups[1].Value);
                    break;
                case "nicovideo.jp":case "nico.ms":
                    m=Regex.Match(path,@"^/(?:watch/)?((?:sm|so|nm)?[0-9]{1,16})$");
                    if(m.Success)return Make("Niconico","www.nicovideo.jp/watch/"+m.Groups[1].Value,m.Groups[1].Value);
                    break;
            }
            return null;
        }

        public Link Expand(CancellationToken token,int hops=0) {
            if (!Short) return this;
            token.ThrowIfCancellationRequested();
            if(hops>=3)throw new InvalidDataException("Too many redirects. Paste the full video URL.");
            var request = (HttpWebRequest)WebRequest.Create(Url);
            request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36";
            request.AllowAutoRedirect = false;
            request.Timeout = 15000;
            using (token.Register(request.Abort))
            using (var response = (HttpWebResponse)request.GetResponse()) {
                Uri target;
                if (Uri.TryCreate(new Uri(Url), response.Headers["Location"] ?? "", out target)) {
                    Link full = One(target.AbsoluteUri);
                    if (full != null && full.Platform==Platform && full.Url!=Url) return full.Expand(token,hops+1);
                }
                throw new InvalidDataException("Could not resolve the short link. Paste the full video URL.");
            }
        }
    }

    internal sealed class Options {
        public static readonly int[] Heights = {0,2160,1440,1080,720,480,360};
        public static readonly int[] Rates={128,192,256,320};
        public static readonly string[] Containers={"mp4","mkv","mp3","original","srt"};
        public static readonly string[] Languages={"Chinese","Chinese (Trad.)","Chinese (Simp.)","English","Japanese","Korean","All languages"};
        static readonly string[] Patterns={
            "(?i)(?:ai-)?(?:zh|cmn|yue)(?:[-_].*)?",
            "(?i)(?:ai-)?zh[-_](?:Hant|TW|HK|MO)(?:[-_].*)?",
            "(?i)(?:ai-)?zh[-_](?:Hans|CN|SG)(?:[-_].*)?",
            "(?i)(?:ai-)?en(?:[-_].*)?","(?i)(?:ai-)?ja(?:[-_].*)?","(?i)(?:ai-)?ko(?:[-_].*)?",
            "all,-live_chat,-danmaku,-comments"
        };
        public string Folder {get;set;}
        public string UiLanguage {get;set;}
        public int Height {get;set;}
        public string Container {get;set;}
        public int Bitrate {get;set;}
        public int Language {get;set;}
        public bool WithSubs {get;set;}
        public bool AutoSubs {get;set;}
        public bool SubsOnly {get{return Container=="srt";}}
        public bool Original {get{return Container=="original";}}
        public bool Audio {get{return Container=="mp3"||Original;}}
        public bool Captions {get{return SubsOnly||WithSubs;}}
        public string Pattern {get{return Patterns[Language]+(AutoSubs?"":",-ai-.*");}}
        public bool Valid {get{return Heights.Contains(Height) && Rates.Contains(Bitrate) && Containers.Contains(Container)
            && Language>=0 && Language<Languages.Length;}}
        public bool SameOutput(Options other) {
            return Container==other.Container && Folder.Equals(other.Folder,StringComparison.OrdinalIgnoreCase)
                && (SubsOnly || Original || (Audio?Bitrate==other.Bitrate:Height==other.Height))
                && Captions==other.Captions && (!Captions || (Language==other.Language && AutoSubs==other.AutoSubs));
        }
        public Options() {
            Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads","ClipNest");
            Container="mp4";
            Bitrate=192;AutoSubs=true;UiLanguage="en";
        }
        public Options Copy() { return (Options)MemberwiseClone(); }
        public string Label { get { return SubsOnly?Languages[Language]:Original?"No encoding":Audio?Bitrate+" kbps":Height == 0 ? "Best available" : Height + "p"; } }

        public static Options Read(string file) {
            try {
                Options p = new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(file));
                if (p != null && p.Valid
                    && !String.IsNullOrWhiteSpace(p.Folder) && Path.IsPathRooted(p.Folder)) return p;
            } catch (Exception) { }
            return new Options();
        }
        public void Save(string file) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file,new JavaScriptSerializer().Serialize(new {Folder,Height,Container,Bitrate,Language,WithSubs,AutoSubs,UiLanguage}),Encoding.UTF8);
        }
    }

    internal sealed class ProgressInfo {
        public string Title, Resolution, Time, Text;
        public double Percent = -1;
        public bool Processing;
        public static string Unquote(string value) {
            return new JavaScriptSerializer().Deserialize<string>(value);
        }
        public static ProgressInfo Read(string line) {
            if (line.StartsWith("CN_TITLE|")) return new ProgressInfo{Title=Unquote(line.Substring(9))};
            var parts = line.Split('|');
            if (parts[0]=="CN_META" && parts.Length>=3) return new ProgressInfo{
                Resolution=parts[1]=="NA"?"":parts[1].Replace("x"," × "), Time=parts[2]=="NA"?"":parts[2] };
            if (parts[0]=="CN_MERGE") return new ProgressInfo{Processing=true, Text=line.Contains("ExtractAudio")?"Converting to MP3…":"Processing media…"};
            if (parts[0]!="CN_UP" || parts.Length < 6) return null;
            string kind = parts[2]=="none" ? "Downloading audio" : "Downloading video";
            double percent;
            if (!Double.TryParse(parts[3].Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out percent)
                || Double.IsNaN(percent) || Double.IsInfinity(percent)) percent = -1;
            var fields = new List<string>{kind};
            if (percent>=0) fields.Add(Math.Min(100,percent).ToString("0.0",CultureInfo.InvariantCulture)+"%");
            if (parts[4].Contains("/s")) fields.Add(parts[4].Trim());
            if (parts[5].Contains(":")) fields.Add("ETA "+parts[5].Trim());
            return new ProgressInfo{Text=String.Join("   ·   ", fields), Percent=Math.Max(-1, Math.Min(100,percent))};
        }
    }

    // A dedicated Windows job keeps yt-dlp, Deno and FFmpeg in the same cancellation scope.
    internal sealed class ChildJob : IDisposable {
        [DllImport("kernel32", SetLastError=true)] static extern IntPtr CreateJobObject(IntPtr a,string n);
        [DllImport("kernel32", SetLastError=true)] static extern bool SetInformationJobObject(IntPtr h,int c,IntPtr p,uint len);
        [DllImport("kernel32", SetLastError=true)] static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32")] static extern bool CloseHandle(IntPtr handle);
        IntPtr handle;
        public ChildJob() {
            handle=CreateJobObject(IntPtr.Zero,null);
            if(handle==IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            // JOBOBJECT_EXTENDED_LIMIT_INFORMATION on Windows x64, LimitFlags = KILL_ON_JOB_CLOSE.
            byte[] limits=new byte[144];
            limits[17]=0x20;
            var buffer = Marshal.AllocHGlobal(limits.Length);
            try {
                Marshal.Copy(limits,0,buffer,limits.Length);
                if(!SetInformationJobObject(handle,9,buffer,(uint)limits.Length)) {
                    var ex = new System.ComponentModel.Win32Exception();
                    Dispose(); throw ex;
                }
            } finally { Marshal.FreeHGlobal(buffer); }
        }
        public void Attach(Process proc) {
            if(!AssignProcessToJobObject(handle,proc.Handle)) {
                var error = new System.ComponentModel.Win32Exception();
                if(!proc.HasExited) { proc.Kill(); throw error; }
            }
        }
        public void Dispose() {
            IntPtr current=Interlocked.Exchange(ref handle,IntPtr.Zero);
            if(current!=IntPtr.Zero) CloseHandle(current);
        }
    }

    internal sealed class Outcome {
        public string MainFile, Warning;
        public int SubtitleCount;
        public string Summary {
            get {
                string s=SubtitleCount>0?"SRT × "+SubtitleCount:"";
                return String.Join("   ·   ",new[]{s,Warning}.Where(x=>!String.IsNullOrWhiteSpace(x)));
            }
        }
    }
    internal static class Engine {
#if TEST
        public static readonly string Tools = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-tools");
#else
        public static readonly string Tools = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ClipNest","tools",ToolSetup.Version);
#endif
        public static string Missing() {
            return new[]{"yt-dlp.exe","ffmpeg.exe","ffprobe.exe","deno.exe"}.FirstOrDefault(x=>!File.Exists(Path.Combine(Tools,x)));
        }
        // Windows CommandLineToArgvW quoting. All arguments are passed directly, without cmd.exe.
        public static string Quote(string value) {
            var b=new StringBuilder("\"");
            int n=0;
            foreach(char ch in value) {
                if(ch=='\\') {n++; continue;}
                if(ch=='"') b.Append('\\',n*2+1);
                else b.Append('\\',n);
                n=0; b.Append(ch);
            }
            return b.Append('\\',n*2).Append('"').ToString();
        }
        internal static List<string> Args(Options options, string stage) {
            string cap = options.Height == 0 ? "" : "[height<="+options.Height+"]";
            string format = "bv*"+cap+"+ba/b"+cap+"/bv"+cap;
            var args=new List<string>{
                "--ignore-config","--no-plugin-dirs","--no-cache-dir","--no-js-runtimes","--js-runtimes","deno:"+Path.Combine(Tools,"deno.exe"),
                "--ffmpeg-location",Tools,"--no-playlist","--playlist-items","1","--match-filters","!is_live & !is_upcoming",
                "--socket-timeout","20","--retries","3","--fragment-retries","3","--extractor-retries","2","--abort-on-unavailable-fragments",
                "--no-overwrites","--windows-filenames","--newline","--color","never","--encoding","utf-8",
                "--progress","--progress-delta","0.35","--progress-template","download:CN_UP|%(progress.status)s|%(info.vcodec)s|%(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s",
                "--progress-template","postprocess:CN_MERGE|%(progress.postprocessor)s",
                "--print","video:CN_TITLE|%(title)j","--no-simulate",
                "--paths",stage,"--output","%(title).68s [%(id).32s].%(ext)s"
            };
            if(options.SubsOnly) {
                args.AddRange(new[]{"--skip-download","--write-subs",options.AutoSubs?"--write-auto-subs":"--no-write-auto-subs",
                    "--sub-langs",options.Pattern,"--sub-format","srt/vtt/best","--convert-subs","srt","--compat-options","no-live-chat",
                    "--extractor-args","youtube:skip=translated_subs","--ignore-no-formats-error"});
                return args;
            }
            args.AddRange(new[]{"--print","before_dl:CN_META|%(resolution)s|%(duration_string)s","--print","after_move:CN_FILE|%(filepath)j"});
            if(options.Audio) {
                args.AddRange(new[]{"--format","ba/b"});
                if(!options.Original)args.AddRange(new[]{"--extract-audio","--audio-format","mp3","--audio-quality",options.Bitrate+"K"});
            } else {
                args.AddRange(new[]{"--format",format,"-S","res,fps,vcodec:h264,acodec:aac",
                    "--merge-output-format",options.Container,"--remux-video",options.Container});
            }
            return args;
        }
        public static Outcome Run(Link link, Options opts, Action<ProgressInfo> update, CancellationToken token) {
            token.ThrowIfCancellationRequested();
            string missing=Missing();
            if(missing!=null) throw new InvalidDataException("A component is missing. Restart ClipNest to repair it.");
            var expanded=link.Expand(token);
            return Execute(expanded.Url, opts, update, token);
        }

        static void Invoke(string tool,IEnumerable<string> args,Action<string> output,Action<string> error,CancellationToken token) {
            token.ThrowIfCancellationRequested();
            var info=new ProcessStartInfo {
                FileName=Path.Combine(Tools,tool+".exe"),WorkingDirectory=Tools,
                Arguments=String.Join(" ",args.Select(Quote)),UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardOutput=true,RedirectStandardError=true,RedirectStandardInput=true,
                StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
            };
            info.EnvironmentVariables["DENO_NO_UPDATE_CHECK"]="1";
            using(var job=new ChildJob())
            using(var proc=new Process{StartInfo=info}) {
                proc.Start(); job.Attach(proc); proc.StandardInput.Close();
                using(token.Register(job.Dispose)) {
                    string failure=null;
                    var err=Task.Run(delegate {
                        string s;
                        while((s=proc.StandardError.ReadLine())!=null) {
                            if(s.StartsWith("ERROR:"))failure=s;
                            else if(error!=null)error(s);
                        }
                    });
                    string line;
                    while((line=proc.StandardOutput.ReadLine())!=null)output(line);
                    proc.WaitForExit();err.GetAwaiter().GetResult();
                    token.ThrowIfCancellationRequested();
                    if(proc.ExitCode!=0) throw new InvalidDataException(tool=="yt-dlp"?Explain(failure):"Could not copy the audio track. Check that the video has audio.");
                }
            }
        }
        static string Fetch(string url,Options o,string stage,Action<ProgressInfo> update,CancellationToken token) {
            var args=Args(o,stage);
            args.Add("--");args.Add(url);
            string result=null;
            Action<string> read=line=>{
                if(line.StartsWith("CN_FILE|")) {result=ProgressInfo.Unquote(line.Substring(8));return;}
                var p=ProgressInfo.Read(line);
                if(p==null)return;
                if(o.SubsOnly && p.Text!=null) p.Text="Processing SRT subtitles…";
                if(o.Audio && p.Text!=null)p.Text=p.Text.Replace("Downloading video","Downloading audio source");
                update(p);
            };
            Invoke("yt-dlp",args,read,line=>{
                if(line.StartsWith("CN_"))read(line);
                else if(line.Contains("Retrying"))update(new ProgressInfo{Text="Connection interrupted. Retrying…"});
            },token);
            if(o.SubsOnly)return null;
            if(String.IsNullOrEmpty(result))throw new InvalidDataException("No download available. Check that the video is published and not live.");
            result=Path.GetFullPath(result);
            if(!String.Equals(Path.GetDirectoryName(result),stage,StringComparison.OrdinalIgnoreCase)
                || (!o.Original && !Path.GetExtension(result).Equals("."+o.Container,StringComparison.OrdinalIgnoreCase))
                || !File.Exists(result) || new FileInfo(result).Length==0)
                throw new InvalidDataException("Incomplete output. Try again or choose a different format.");
            return result;
        }
        // Copy only. Never silently fall back to a lossy encoder for unknown codecs.
        static string CopyAudio(string input,string stage,CancellationToken token) {
            string codec=null;
            Invoke("ffprobe",new[]{"-v","error","-select_streams","a:0","-show_entries","stream=codec_name",
                "-of","default=nw=1:nk=1",input},s=>codec=s.Trim(),null,token);
            if(String.IsNullOrEmpty(codec))throw new InvalidDataException("No readable audio track found.");
            string ext;
            switch(codec) {
                case "aac":case "alac":ext="m4a";break;
                case "opus":case "flac":case "mp3":ext=codec;break;
                case "vorbis":ext="ogg";break;
                default:ext="mka";break;
            }
            string output=Path.Combine(stage,"audio-copy."+ext);
            Invoke("ffmpeg",new[]{"-v","error","-nostdin","-n","-i",input,"-map","0:a:0","-vn","-sn","-dn",
                "-c:a","copy",output},s=>{},null,token);
            if(!File.Exists(output)||new FileInfo(output).Length==0)throw new InvalidDataException("Could not copy the audio track.");
            return output;
        }
        static bool IsCaption(string path) {
            if(!Path.GetExtension(path).Equals(".srt",StringComparison.OrdinalIgnoreCase))return false;
            return File.ReadLines(path).Take(30).Any(line=>Regex.IsMatch(line,@"^\s*\d+:\d\d:\d\d[,.]\d{3}\s+-->\s+\d+:\d\d:\d\d[,.]\d{3}"));
        }
        internal static Outcome Execute(string url, Options opts, Action<ProgressInfo> update, CancellationToken token) {
            if(!opts.Valid)throw new InvalidDataException("Unsupported download settings.");
            string folder=Path.GetFullPath(opts.Folder);
            string stage=Path.Combine(folder,".cn-"+Guid.NewGuid().ToString("N").Substring(0,16));
            Directory.CreateDirectory(stage);
            try {
                var result=new Outcome();
                string stem=null;
                var files=new List<KeyValuePair<string,string>>();
                if(!opts.SubsOnly) {
                    string media=Fetch(url,opts,stage,update,token);
                    stem=Path.GetFileNameWithoutExtension(media);
                    if(opts.Original) {
                        update(new ProgressInfo{Text="Copying the audio track…"});
                        media=CopyAudio(media,stage,token);
                    }
                    files.Add(new KeyValuePair<string,string>(media,Path.GetExtension(media)));
                }
                if(opts.Captions) {
                    // A subtitle endpoint may fail independently of an otherwise good media file.
                    update(new ProgressInfo{Text="Looking for subtitles…"});
                    var sub=opts.Copy(); sub.Container="srt";
                    try { Fetch(url,sub,stage,update,token); }
                    catch(InvalidDataException){ result.Warning="Some subtitles could not be saved"; }
                    token.ThrowIfCancellationRequested();
                    foreach(string path in Directory.GetFiles(stage,"*.srt").OrderBy(s=>s)) {
                        if(!IsCaption(path))continue;
                        string subName=Path.GetFileNameWithoutExtension(path);
                        int dot=subName.LastIndexOf('.');
                        string code=dot>0?subName.Substring(dot+1):"";
                        if(!Regex.IsMatch(code,@"^[A-Za-z0-9_-]{1,64}$"))continue;
                        if(stem==null)stem=subName.Substring(0,dot);
                        files.Add(new KeyValuePair<string,string>(path,"."+code+".srt"));
                        result.SubtitleCount++;
                    }
                    if(result.SubtitleCount==0) {
                        if(opts.SubsOnly)throw new InvalidDataException(result.Warning==null?"No matching subtitles. Choose another language or check the available tracks.":"Could not fetch subtitles. Try later or choose another language.");
                        result.Warning=result.Warning==null?"Selected subtitles unavailable":"Could not fetch subtitles";
                    }
                }
                token.ThrowIfCancellationRequested();
                result.MainFile=Publish(folder,stem,files);
                return result;
            } finally {
                for(int i=0;i<5;i++) {
                    try {
                        foreach(string path in Directory.GetFiles(stage)) File.Delete(path);
                        Directory.Delete(stage,false);break;
                    } catch(IOException){Thread.Sleep(120);}
                    catch(UnauthorizedAccessException){break;}
                }
            }
        }
        // Give a media file and all its sidecars the same suffix, including on name collisions.
        static string Publish(string folder,string stem,List<KeyValuePair<string,string>> files) {
            if(files.Count==0||String.IsNullOrEmpty(stem))throw new InvalidDataException("No files to save.");
            if(files.Select(p=>p.Value).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=files.Count)
                throw new InvalidDataException("Duplicate subtitle tracks found. Try a single language.");
            for(int n=1;n<=10000;n++) {
                string name=Path.Combine(folder,stem+(n==1?"":" ("+n+")"));
                var paths=files.Select(p=>name+p.Value).ToArray();
                if(paths.Any(p=>File.Exists(p)||Directory.Exists(p)))continue;
                int moved=0;
                try {
                    for(;moved<files.Count;moved++)File.Move(files[moved].Key,paths[moved]);
                    return paths[0];
                } catch(IOException) {
                    for(int i=moved-1;i>=0;i--)File.Move(paths[i],files[i].Key);
                    if(!File.Exists(paths[moved])&&!Directory.Exists(paths[moved]))throw;
                }
            }
            throw new IOException("Too many files with this name. Choose a different folder.");
        }
        public static string MoveUnique(string file,string folder) {
            return Publish(folder,Path.GetFileNameWithoutExtension(file),new List<KeyValuePair<string,string>> {
                new KeyValuePair<string,string>(file,Path.GetExtension(file)) });
        }
        public static string Explain(string err) {
            string s=(err??"").ToLowerInvariant();
            if(s.Contains("disk full") || s.Contains("space left") || s.Contains("winerror 112")) return "Not enough disk space. Choose a different folder.";
            if(s.Contains("permission denied") || s.Contains("access is denied")) return "Cannot write here. Choose a different folder.";
            if(s.Contains("file name too long") || s.Contains("winerror 206")) return "File name or path too long. Choose a shorter path.";
            if(s.Contains("format is not available") || s.Contains("no video formats")) return "No matching streams. Change the format or quality.";
            if(s.Contains("ip address is blocked")||s.Contains("ip may be blocked"))return "The site blocked this connection. Try again later.";
            if(s.Contains("private") || s.Contains("login") || s.Contains("sign in") || s.Contains("members") || s.Contains("cookies") || s.Contains("premium"))
                return "This video requires sign-in, verification or membership. Only public videos are supported.";
            if(s.Contains("country") || s.Contains("region") || s.Contains("geo restricted")) return "This video is unavailable in your region.";
            if(s.Contains("unavailable") || s.Contains("not available") || s.Contains("404") || s.Contains("not found") || s.Contains("removed")) return "Video unavailable or removed. Check the link.";
            if(s.Contains("429") || s.Contains("412") || s.Contains("403")) return "The site refused the request. Try again later.";
            if(s.Contains("timed out") || s.Contains("network") || s.Contains("unable to download") || s.Contains("connection") || s.Contains("ssl")) return "Connection failed. Check your network and retry.";
            if(s.Contains("ffmpeg") || s.Contains("postprocessing")) return "Media processing failed. Try MKV and check available disk space.";
            return "Download failed. Check that the video is public, or update the tools and retry.";
        }
    }
}

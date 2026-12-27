using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace ClipNest {
    // Only these exact upstream releases can be installed. No shell, PATH lookup or remote manifest.
    internal static class ToolSetup {
        internal const string Version = "2026.12.12-2.9.10-9.1";
        internal sealed class Binary {
            public readonly string FileName, Member, Digest;
            public Binary(string name,string member,string digest) {
                FileName=name;Member=member;Digest=digest;
            }
        }
        internal sealed class Package {
            public readonly string Name, Url, Digest, Cache;
            public readonly long Size;
            public readonly Binary[] Files;
            public Package(string name,string url,string cache,long size,string digest,params Binary[] files) {
                Name=name; Url="https://github.com/"+url; Cache=cache; Size=size; Digest=digest; Files=files;
            }
        }
        const string DlpHash="4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6";
        const string FFBase="ffmpeg-9.1-essentials_build/bin/";
        internal static readonly Package[] Packages={
            new Package("yt-dlp","yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe",
                "yt-dlp-2026.12.12.exe",23676803,DlpHash,new Binary("yt-dlp.exe",null,DlpHash)),
            new Package("Deno","denoland/deno/releases/download/v2.9.10/deno-x86_64-pc-windows-msvc.zip",
                "deno-2.9.10.zip",44231544,"A450F28DE01BCAD49005EB4A1963883E871C19A0A1F642292882E5D079F3482D",
                new Binary("deno.exe","deno.exe","428008EA031E5DE664A50D321E1F628BDE45D6D40D333E861868B1AF412340B2")),
            new Package("FFmpeg + FFprobe","GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip",
                "ffmpeg-9.1.zip",119467219,"B9BBBB3ACECE000CBEEC994F856649354E52C773807841E78908374B24D658FD",
                new Binary("ffmpeg.exe",FFBase+"ffmpeg.exe","ED8F66CB877087A96F5BBB40A2944F0E764F2AD8870D5CB647360D912E62BC07"),
                new Binary("ffprobe.exe",FFBase+"ffprobe.exe","DF0199F606FAA88E9AD192732A7C3987ACFB647663534C297772E17730611A08"))
        };
        internal sealed class Progress {
            public string Operation, Name;
            public long Bytes, Total;
            public Progress(string op,string name="",long count=0,long total=0) {
                Operation=op;Name=name;Bytes=count;Total=total;
            }
        }
        internal const string Checking="Checking components…", Fetching="Preparing ClipNest", Verifying="Verifying components…";
        internal const string NetworkError="Could not download components. Check your connection to GitHub and retry.";
        internal const string Invalid="Verification failed. No unverified files were used. Retry the download.";
        internal const string StorageError="Could not save components. Check free space and folder permissions, then retry.";
        internal const string Busy="Another copy of ClipNest is setting up. Try again in a moment.";
        internal static bool Matches(string path,string hash) {
            if(!File.Exists(path))return false;
            using(var file=File.OpenRead(path))
            using(var sha=SHA256.Create()) {
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")==hash;
            }
        }
        internal delegate void Fetch(Package package,string target,Action<long> progress,CancellationToken token);

        static void Download(Package package,string path,Action<long> progress,CancellationToken token) {
            Uri address=new Uri(package.Url);
            for(int hop=0;hop<5;hop++) {
                token.ThrowIfCancellationRequested();
                if(address.Scheme!="https" || !address.IsDefaultPort || address.UserInfo!="" ||
                    !(address.Host=="github.com" || address.Host=="release-assets.githubusercontent.com" ||
                      address.Host=="objects.githubusercontent.com"))throw new InvalidDataException(Invalid);
                var request=(HttpWebRequest)WebRequest.Create(address);
                request.UserAgent="ClipNest/1.3.0";
                request.AllowAutoRedirect=false;
                request.Timeout=30000;request.ReadWriteTimeout=30000;
                using(token.Register(request.Abort))
                using(var response=(HttpWebResponse)request.GetResponse()){
                    if((int)response.StatusCode>=300 && (int)response.StatusCode<400) {
                        Uri next;
                        if(!Uri.TryCreate(address,response.Headers["Location"],out next))throw new WebException(NetworkError);
                        address=next;continue;
                    }
                    if(response.StatusCode!=HttpStatusCode.OK)throw new WebException(NetworkError);
                    if(response.ContentLength>=0 && response.ContentLength!=package.Size)throw new InvalidDataException(Invalid);
                    using(var stream=response.GetResponseStream())
                    using(var output=new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.None)){
                        byte[] buffer=new byte[81920];
                        long bytes=0,last=0;
                        while(true){
                            token.ThrowIfCancellationRequested();
                            int n;
                            try { n=stream.Read(buffer,0,buffer.Length); }
                            catch(IOException ex){throw new WebException(NetworkError,ex);}
                            if(n==0)break;
                            bytes+=n;
                            if(bytes>package.Size)throw new InvalidDataException(Invalid);
                            output.Write(buffer,0,n);
                            if(bytes-last>=262144 || bytes==package.Size){ progress(bytes);last=bytes; }
                        }
                        if(bytes!=package.Size)throw new WebException(NetworkError);
                    }
                    return;
                }
            }
            throw new WebException(NetworkError);
        }
        static void Install(Package package,string source,string root,CancellationToken token) {
            if(new FileInfo(source).Length!=package.Size || !Matches(source,package.Digest))throw new InvalidDataException(Invalid);
            foreach(var bin in package.Files) {
                token.ThrowIfCancellationRequested();
                var dest=Path.Combine(root,bin.FileName);
                if(Matches(dest,bin.Digest))continue;
                var temp=source;
                try {
                    if(bin.Member!=null) {
                        temp=source+"."+bin.FileName+".part";
                        using(var file=File.OpenRead(source))
                        using(var zip=new ZipArchive(file,ZipArchiveMode.Read)) {
                            var entry=zip.GetEntry(bin.Member);
                            if(entry==null)throw new InvalidDataException(Invalid);
                            using(var input=entry.Open())
                            using(var output=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
                                input.CopyTo(output);
                        }
                        if(!Matches(temp,bin.Digest))throw new InvalidDataException(Invalid);
                    }
                    token.ThrowIfCancellationRequested();
                    if(File.Exists(dest))File.Replace(temp,dest,null);
                    else File.Move(temp,dest);
                } finally { if(temp!=source && File.Exists(temp))File.Delete(temp); }
            }
        }
        internal static void Ensure(string root,Action<Progress> report,CancellationToken token,Fetch fetch=null) {
            token.ThrowIfCancellationRequested();
            Directory.CreateDirectory(root);
            if(fetch==null)fetch=Download;
            report(new Progress(Checking));
            // Hold a per-directory lock only during setup. A second window may retry safely.
            FileStream gate;
            try {gate=new FileStream(Path.Combine(root,"setup.lock"),FileMode.OpenOrCreate,FileAccess.Write,FileShare.None);}
            catch(IOException e){throw new IOException(Busy,e);}
            using(gate){
                var needed=Packages.Where(p=>p.Files.Any(b=>!Matches(Path.Combine(root,b.FileName),b.Digest))).ToArray();
                long total=needed.Sum(p=>p.Size),done=0;
                foreach(var package in needed) {
                    token.ThrowIfCancellationRequested();
                    string source=Path.Combine(root,"."+package.Cache+".part");
                    Action<long> update=n=>report(new Progress(Fetching,package.Name,done+n,total));
                    try {
                        for(int attempt=0;;attempt++) {
                            token.ThrowIfCancellationRequested();
                            update(0);
                            try {fetch(package,source,update,token);break;}
                            catch(WebException ex) {
                                if(ex.Response!=null)ex.Response.Dispose();
                                token.ThrowIfCancellationRequested();
                                if(attempt>=2)throw;
                                report(new Progress("Connection interrupted. Retrying…",package.Name,done,total));
                                if(token.WaitHandle.WaitOne(1000*(attempt+1)))token.ThrowIfCancellationRequested();
                            }
                        }
                        token.ThrowIfCancellationRequested();
                        report(new Progress(Verifying,package.Name,done+package.Size,total));
                        Install(package,source,root,token);
                        done+=package.Size;
                    } finally { if(File.Exists(source))File.Delete(source); }
                }
                token.ThrowIfCancellationRequested();
            }
        }
    }
}

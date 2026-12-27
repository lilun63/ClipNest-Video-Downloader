using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;

namespace ClipNest {
    internal static class SetupTests {
        internal static void Run(string dir) {
            Action<ToolSetup.Progress> ignore=p=>{};
            var none=CancellationToken.None;
            ToolSetup.Ensure(Engine.Tools,ignore,none,(p,file,progress,token)=>{
                throw new Exception("Warm startup attempted to download "+p.Name);
            });
            Checks.Verify(Engine.Missing()==null,"second startup works offline");
            string work=Path.Combine(dir,"first run 測試 "+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try {
                string ytdlp=Path.Combine(work,"yt-dlp.exe");
                string first=Path.Combine(Engine.Tools,"yt-dlp.exe");
                int attempts=0;
                bool refused=false,canceled=false;
                try {
                    ToolSetup.Ensure(work,ignore,none,(p,file,progress,token)=>{
                        // Exact length but incorrect contents must fail before publication.
                        using(var f=File.Create(file))f.SetLength(p.Size);
                    });
                } catch(InvalidDataException){refused=true;}
                Checks.Verify(refused && !File.Exists(ytdlp) && !Directory.GetFiles(work,"*.part").Any(),"reject wrong digest, remove partial download");
                File.WriteAllText(ytdlp,"damaged");
                using(var cancel=new CancellationTokenSource()) {
                    try {
                        ToolSetup.Ensure(work,ignore,cancel.Token,(p,file,progress,token)=>{
                            if(++attempts==1)throw new WebException("simulated disconnect");
                            if(p==ToolSetup.Packages[0])File.Copy(first,file);
                            else {File.WriteAllText(file,"truncated");cancel.Cancel();}
                        });
                    } catch(OperationCanceledException){canceled=true;}
                }
                Checks.Verify(attempts==3 && ToolSetup.Matches(ytdlp,ToolSetup.Packages[0].Digest),"retry network error and repair damaged component");
                Checks.Verify(canceled && !File.Exists(Path.Combine(work,"deno.exe")) && !Directory.GetFiles(work,"*.part").Any(),"cancel leaves only verified tools");
                using(var cancel=new CancellationTokenSource()) {
                    string resume=null;
                    try {
                        ToolSetup.Ensure(work,ignore,cancel.Token,(p,file,progress,token)=>{resume=p.Name;cancel.Cancel();});
                    } catch(OperationCanceledException){}
                    Checks.Verify(resume=="Deno","retry skips completed downloads");
                }
                using(File.Open(Path.Combine(work,"setup.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                    bool locked=false;
                    try{ToolSetup.Ensure(work,ignore,none,(p,file,progress,token)=>{throw new Exception();});}
                    catch(IOException e){locked=e.Message==ToolSetup.Busy;}
                    Checks.Verify(locked,"prevent concurrent setup");
                }
            } finally {
                foreach(string file in Directory.GetFiles(work))File.Delete(file);
                Directory.Delete(work);
            }
        }
    }
}

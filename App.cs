using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Linq;

[assembly:System.Reflection.AssemblyVersion("1.5.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.5.0.0")]
partial class Converter : Form {
 TextBox log; Tile source,target; string[] selected;
 Tile start,stop,open,choose1,choose2;
 Label status,time,current;
 Meter bar,one;
 volatile bool cancel;
 readonly string[] extensions={"mp4","mkv","mov","webm","avi","mp4"};
 readonly string[] profiles={"MP4   ·   H.264 / AAC","MKV   ·   H.264 / AAC","MOV   ·   H.264 / AAC","WebM   ·   VP9 / Opus","AVI   ·   MPEG-4 / MP3","MP4   ·   H.265 (HEVC) / AAC"};
 readonly HashSet<string> inputs=new HashSet<string>("mov mp4 mkv webm avi mxf m4v mpg mpeg vob m2ts mts ts wmv asf flv f4v 3gp 3g2 ogv divx dv m2v m2t mod tod rm rmvb qt mpegts mk3d mpeg4 m1v vro ogm amv".Split(' '),StringComparer.OrdinalIgnoreCase);
 Tile format;
 string ext="mp4";
 int profile;
 bool running, automatic=true;
 Process active;
 readonly object gate=new object();
 void SetFolder(bool src,string path){
   if(src){selected=null;source.Text=path;if(automatic)target.Text=Path.Combine(path,ext.ToUpperInvariant());}
   else {automatic=false;target.Text=path;}
   ResetProgress();
 }
 void ResetProgress(){
   open.Enabled=Directory.Exists(target.Text);
   status.Text=L("Bereit");bar.Value=one.Value=0;current.Text="";time.Text="";Invalidate(true);ScanRates();
 }
 void SelectProfile(int i){
   profile=i;ext=extensions[i];format.Text=profiles[i];
   if(automatic && source.Text!="")target.Text=Path.Combine(source.Text,ext.ToUpperInvariant());
   ResetProgress();
 }
 void Choose(bool src){
   using(var d=new FolderBrowserDialog()){
     d.Description=src?L("Quelle"):L("Zielordner");
     d.SelectedPath=src?source.Text:target.Text;
     if(d.ShowDialog(this)==DialogResult.OK)SetFolder(src,d.SelectedPath);
   }
 }
 public Converter(){
   InitLanguage();Design();
   if(Environment.GetCommandLineArgs().Length==1)Shown+=async(s,e)=>await EnsureTools();
   Log(L("Bereit"));
   start.Click+=async(s,e)=>await Run();
   stop.Click+=(s,e)=>{cancel=true;stop.Enabled=false;status.Text=L("Abbruch läuft …");lock(gate){try{if(active!=null)active.Kill();}catch(InvalidOperationException){}}};
   FormClosing+=(s,e)=>{if(checking)e.Cancel=true;else if(running){e.Cancel=true;stop.PerformClick();}};
 }
 void UI(Action a){if(InvokeRequired) Invoke(a); else a();}
 void Log(string msg){UI(()=>AppendLog(msg));}
 static string Quote(string s){return "\""+s+"\"";}
 string Execute(string exe,string args,Action<string> progress){
   var info=new ProcessStartInfo(Path.Combine(toolsDir,exe+".exe"),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
   using(var p=new Process{StartInfo=info}){
     lock(gate){if(cancel)throw new OperationCanceledException(); p.Start();active=p;}
     try{
       var errors=p.StandardError.ReadToEndAsync();var result=new StringBuilder();string line;
       while((line=p.StandardOutput.ReadLine())!=null){if(progress==null)result.AppendLine(line);else progress(line);}
       p.WaitForExit();if(cancel)throw new OperationCanceledException();
       if(p.ExitCode!=0)throw new Exception(exe+" "+errors.Result.Trim());
       return result.ToString();
     } finally{lock(gate){active=null;}}
   }
 }
 class Clip {public string path,dest,rate;public bool hdr;public double duration;}
 static double Number(string s){return double.Parse(s,CultureInfo.InvariantCulture);}
 static double Rate(string s){var v=s.Split('/');return Number(v[0])/Number(v[1]);}
 static double Duration(Dictionary<string,string> data){
   double d;
   if(!data.ContainsKey("duration")||!double.TryParse(data["duration"],NumberStyles.Float,CultureInfo.InvariantCulture,out d)||d<=0)return 0;
   return d;
 }
 Clip Probe(string path,string dest){
   var lines=Execute("ffprobe","-v error -select_streams V:0 -show_entries stream=color_transfer,r_frame_rate,avg_frame_rate:format=duration -of default=nw=1 "+Quote(path),null);
   var data=lines.Split('\n').Where(x=>x.Contains("=")).Select(x=>x.Trim().Split('=')).ToDictionary(x=>x[0],x=>x[1]);
   string rate=data["r_frame_rate"];
   if(!(Rate(rate)>0 && Rate(rate)<=120)) rate=data["avg_frame_rate"];
   string transfer;data.TryGetValue("color_transfer",out transfer);
   return new Clip{path=path,dest=dest,rate=rate,hdr=transfer=="arib-std-b67"||transfer=="smpte2084",duration=Duration(data)};
 }
 void Batch(string src,string dst,bool estimate){
   var files=selected ?? Directory.GetFiles(src).Where(x=>inputs.Contains(Path.GetExtension(x).TrimStart('.')) && !x.EndsWith(".part."+ext,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x).ToArray();
   if(files.Length==0){UI(()=>status.Text=L("Keine Videodateien gefunden"));Log(L("Keine Videodateien gefunden")+"   "+src);return;}
   if(!estimate)Directory.CreateDirectory(dst);
   var reserved=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var jobs=new List<Clip>();int skipped=0,failed=0,done=0;
   foreach(string path in files){
     if(cancel)throw new OperationCanceledException();
     UI(()=>status.Text=L("Prüfe Dateien")+"   "+(jobs.Count+skipped+failed+1)+" / "+files.Length);
     string stem=Path.GetFileNameWithoutExtension(path);
     string dest=Path.Combine(dst,stem+"."+ext);
     if(!reserved.Add(dest)){
       string alt=Path.Combine(dst,Path.GetFileName(path));
       dest=alt+"."+ext;
       int n=2;while(!reserved.Add(dest))dest=alt+"-"+(n++)+"."+ext;
     }
     if(File.Exists(dest)){skipped++;Log(L("Übersprungen")+"   "+Path.GetFileName(path));continue;}
     try{jobs.Add(Probe(path,dest));}catch(OperationCanceledException){throw;}catch(Exception ex){failed++;Log(L("Fehler")+"   "+Path.GetFileName(path)+"   "+ex.Message);}
   }
   long before=0,after=0;double total=jobs.Sum(x=>x.duration),finished=0,encoded=0;
   var clock=Stopwatch.StartNew();
   for(int i=0;i<jobs.Count;i++){
     if(cancel)throw new OperationCanceledException();
     var c=jobs[i];string name=Path.GetFileName(c.path);
     string tmp=Path.Combine(estimate?Path.GetTempPath():dst,Guid.NewGuid()+".part."+ext);
     Log(L("Start")+"   "+name+(c.hdr?"   HDR → SDR":""));
     UI(()=>{one.Value=0;current.Text=name;status.Text=L("Datei")+" "+(i+1)+" / "+jobs.Count;});
     string video="-c:v libx264 -preset veryfast -crf 18";
     string audio="-c:a aac -b:a 192k";
     if(ext=="mov"||ext=="mp4")audio+=" -movflags +faststart";
     if(profile==5)video="-c:v libx265 -preset fast -crf 23 -tag:v hvc1";
     if(ext=="webm"){video="-c:v libvpx-vp9 -row-mt 1 -deadline good -cpu-used 4 -crf 30 -b:v 0";audio="-c:a libopus -b:a 160k -ar 48000 -ac 2";}
     if(ext=="avi"){video="-c:v mpeg4 -q:v 3";audio="-c:a libmp3lame -b:a 192k -ar 48000 -ac 2";}
     int level=levels[profile];
     video=video.Replace("-crf 18","-crf "+new[]{18,23,28}[level]).Replace("-crf 23 -tag","-crf "+new[]{23,27,31}[level]+" -tag").Replace("-crf 30","-crf "+new[]{30,35,40}[level]).Replace("-q:v 3","-q:v "+new[]{3,6,10}[level]);
     if(level>0)audio=audio.Replace("192k","128k").Replace("160k","128k");
     if(rates[profile]>0){
       video=System.Text.RegularExpressions.Regex.Replace(video,@" -(crf|q:v|b:v) \d+","")+" -b:v "+rates[profile]+"k";
       audio=audio.Replace("192k","128k").Replace("160k","128k");
     }
     string vf="pad=ceil(iw/2)*2:ceil(ih/2)*2";
     int n=sizes[profile];
     if(n>0){
       int w=widths[n],h=heights[n];
       vf="scale=w='min(iw,if(gte(iw,ih),"+w+","+h+"))':h='min(ih,if(gte(iw,ih),"+h+","+w+"))':force_original_aspect_ratio=decrease:force_divisible_by=2:flags=lanczos";
     }
     if(c.hdr)vf+=",zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=tonemap=mobius:peak=10,zscale=t=bt709:m=bt709:r=tv,format=yuv420p,sidedata=mode=delete";
     try{
       string options=" -map 0:V:0 -map 0:a:0? -vf "+Quote(vf)+" -r "+c.rate+" -fps_mode cfr "+video+" -pix_fmt yuv420p "+(c.hdr?"-color_primaries bt709 -color_trc bt709 -colorspace bt709 ":"")+audio+Metadata(c.path)+" "+Quote(tmp);
       string prefix="-v error -nostdin -nostats -n ";
       if(estimate){
         if(!(c.duration>0))throw new IOException(L("Länge unbekannt"));
         int count=c.duration<=9?1:3;
         double length=count==1?c.duration:3;
         long sampled=0;
         for(int k=0;k<count;k++){
           double offset=(k+.5)*c.duration/count-length/2;
           string seek=count==1?"":"-ss "+offset.ToString("F4",CultureInfo.InvariantCulture)+" ";
           Execute("ffmpeg",prefix+seek+"-i "+Quote(c.path)+(count==1?"":" -t 3")+options,null);
           sampled+=new FileInfo(tmp).Length;File.Delete(tmp);
           UI(()=>{one.Value=100*(k+1)/count;bar.Value=(int)(100*(i+(k+1.0)/count)/jobs.Count);});
         }
         long expected=checked((long)Math.Round(sampled*c.duration/(count*length)));
         long original=new FileInfo(c.path).Length;
         before+=original;after+=expected;done++;
         Log(name+"   ≈ "+Sizes(original,expected));continue;
       }
       Execute("ffmpeg",prefix+"-progress pipe:1 -i "+Quote(c.path)+options,line=>{
         long us;if(!line.StartsWith("out_time_us=")||!long.TryParse(line.Substring(12),out us))return;
         if(c.duration<=0){UI(()=>time.Text=L("Länge unbekannt"));return;} double sec=Math.Max(0,Math.Min(c.duration,us/1000000.0));
         double left=clock.Elapsed.TotalSeconds*(total-finished-sec)/Math.Max(.01,encoded+sec);
         UI(()=>{if(cancel)return;
           bar.Value=(int)Math.Min(99,100*(finished+sec)/total);one.Value=(int)Math.Min(100,100*sec/c.duration);
           status.Text=String.Format(L("Datei")+" {0} / {1}",i+1,jobs.Count);
           current.Text=one.Value+" %    "+name;
           time.Text=encoded+sec<.5?L("Restzeit wird berechnet …"):left<1?L("Abschluss läuft …"):L("Noch ca.")+" "+TimeSpan.FromSeconds(Math.Ceiling(left)).ToString("c");
         });
       });
       if(cancel)throw new OperationCanceledException();
       long a=new FileInfo(c.path).Length,b=new FileInfo(tmp).Length;File.Move(tmp,c.dest);before+=a;after+=b;done++;encoded+=c.duration;Log(L("Fertig")+"   "+Path.GetFileName(c.dest)+"  "+Sizes(a,b));
     }catch(OperationCanceledException){throw;}catch(Exception ex){failed++;Log(L("Fehler")+"   "+name+"   "+ex.Message);}
     finally{if(File.Exists(tmp))File.Delete(tmp);}
     finished+=c.duration;
   }
   string summary=L("Fertig")+" "+done+"   ·   "+L("Übersprungen")+" "+skipped+"   ·   "+L("Fehler")+" "+failed;
   if(estimate){
     string result=done==0?"—": "≈ "+Sizes(before,after);
     Log(summary);Log(L("Geschätzt")+"   "+result);
     UI(()=>{status.Text=L("Geschätzt")+"   "+done+" / "+(done+failed);current.Text=result;time.Text="";one.Value=0;bar.Value=100;});
     return;
   }
   Log(summary);if(done>0)Log(L("Gesamt")+"  "+Sizes(before,after));UI(()=>{status.Text=summary;bar.Value=100;one.Value=0;current.Text=done>0?Sizes(before,after):"";time.Text=L("Dauer")+" "+clock.Elapsed.ToString(@"hh\:mm\:ss");});
 }
 async Task Run(bool estimate=false){
   if(running||checking||!await EnsureTools())return;
   if(source.Text==""||target.Text==""){MessageBox.Show(L("Bitte Videos oder einen Quellordner auswählen."));return;}
   string src=source.Text,dst=target.Text;
   if(String.Equals(Path.GetFullPath(src).TrimEnd('\\'),Path.GetFullPath(dst).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)){
     MessageBox.Show(L("Bitte einen anderen Zielordner wählen."));return;
   }
   Log(profiles[profile]+"  ·  "+Choice(true)+"  ·  "+Choice(false));
   scanId++;running=true;cancel=false;tags.Enabled=slider.Enabled=preview.Enabled=resolution.Enabled=compression.Enabled=settings.Enabled=update.Enabled=format.Enabled=start.Enabled=choose1.Enabled=choose2.Enabled=false;stop.Enabled=true;stop.Visible=true;start.Visible=false;
   bar.Value=one.Value=0;time.Text=estimate?L("Größe schätzen"):L("Restzeit wird berechnet …");current.Text="";Log(src+" → "+dst);
   try{await Task.Run(()=>Batch(src,dst,estimate));}
   catch(Exception ex){status.Text=cancel?L("Abgebrochen"):L("Fehler");Log(cancel?L("Abgebrochen"):ex.Message);current.Text="";}
   finally{running=false;stop.Visible=false;start.Visible=true;stop.Enabled=false;tags.Enabled=slider.Enabled=preview.Enabled=resolution.Enabled=compression.Enabled=settings.Enabled=update.Enabled=format.Enabled=start.Enabled=choose1.Enabled=choose2.Enabled=true;open.Enabled=Directory.Exists(dst);if(!time.Text.StartsWith(L("Dauer")))time.Text="";}
 }
 [STAThread] static void Main(string[] args){
   Application.EnableVisualStyles();
   var f=new Converter();
   if(args.Length>=3 && args[0]=="--test"){
     f.Shown+=async(s,e)=>{f.Hide();if(args.Length==4)f.SelectProfile(int.Parse(args[3]));f.SetFolder(true,args[1]);f.SetFolder(false,args[2]);await f.Run();Console.WriteLine(f.log.Text);f.Close();};
   }
   Application.Run(f);
 }
}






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

[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")]
partial class Converter : Form {
 TextBox source,target,log;
 Button start,stop,open,choose1,choose2;
 Label status,time,current;
 Meter bar,one;
 volatile bool cancel;
 readonly string[] extensions={"mp4","mkv","mov","webm","avi","mp4"};
 readonly string[] profiles={"MP4   ·   H.264 / AAC   –   Standard","MKV   ·   H.264 / AAC","MOV   ·   H.264 / AAC","WebM   ·   VP9 / Opus","AVI   ·   MPEG-4 / MP3","MP4   ·   H.265 (HEVC) / AAC"};
 readonly HashSet<string> inputs=new HashSet<string>("mov mp4 mkv webm avi mxf m4v mpg mpeg vob m2ts mts ts wmv asf flv f4v 3gp 3g2 ogv divx dv m2v m2t mod tod rm rmvb qt mpegts mk3d mpeg4 m1v vro ogm amv".Split(' '),StringComparer.OrdinalIgnoreCase);
 ComboBox format;
 string ext="mp4";
 int profile;
 bool running, automatic=true;
 Process active;
 readonly object gate=new object();
 Color teal=Color.FromArgb(0,107,99);
 T Add<T>(T c,int x,int y,int w,int h,string text) where T:Control {
   c.SetBounds(x,y>=260?y+56:y,w,h); c.Text=text; Controls.Add(c); return c;
 }
 Label Caption(string s,int y) {
   var l=Add(new Label(),24,y,690,25,s); l.Font=new Font(Font,FontStyle.Bold); return l;
 }
 Button Btn(string s,int x,int y,int w) {
   var b=Add(new Button(),x,y,w,36,s); b.FlatStyle=FlatStyle.Flat; b.BackColor=Color.White;
   b.FlatAppearance.BorderColor=Color.LightSlateGray; b.Cursor=Cursors.Hand; return b;
 }
 void Drop(Control c,bool src) {
   c.AllowDrop=true;
   c.DragEnter+=(s,e)=>{if(!running && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect=DragDropEffects.Copy;};
   c.DragDrop+=(s,e)=>{
     var paths=(string[])e.Data.GetData(DataFormats.FileDrop);
     if(paths.Length==1 && Directory.Exists(paths[0])) SetFolder(src,paths[0]);
     else MessageBox.Show("Bitte genau einen Ordner hineinziehen.");
   };
 }
 void SetFolder(bool src,string path) {
   if(src){source.Text=path;if(automatic)target.Text=Path.Combine(path,ext.ToUpperInvariant());}
   else {automatic=false;target.Text=path;}
   open.Enabled=Directory.Exists(target.Text);
   status.Text="Bereit"; bar.Value=one.Value=0; current.Text="";time.Text="";
 }
 void Choose(bool src) {
   using(var d=new FolderBrowserDialog()){
     d.Description=src?"Ordner mit Videodateien":"Zielordner für Dateien";
     d.SelectedPath=src?source.Text:target.Text;
     if(d.ShowDialog(this)==DialogResult.OK) SetFolder(src,d.SelectedPath);
   }
 }
 public Converter(){
   Text="ClipHarbor   v"+VersionText+"   ·   Video-Konverter"; Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(244,247,250);
   ForeColor=Color.FromArgb(25,45,65); ClientSize=new Size(740,696);
   FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
   AutoScaleMode=AutoScaleMode.Dpi; AutoScroll=true;
   var title=Add(new Label(),22,12,168,42,"ClipHarbor");title.Font=new Font("Segoe UI",20,FontStyle.Bold);title.ForeColor=teal;
   Add(new Label(),24,58,690,24,"Originalauflösung   •   HDR → SDR   •   Erste Tonspur   •   Ohne Unterordner");
   var a=Caption("Quelle   ·   Ordner hier hineinziehen",96);
   var b=Caption("Ziel   ·   Ordner hineinziehen oder auswählen",181);
   source=Add(new TextBox(),24,124,552,32,"");target=Add(new TextBox(),24,209,552,32,"");
   foreach(var box in new[]{source,target}) {box.ReadOnly=true;box.BackColor=Color.White;box.Font=new Font("Segoe UI",12);}
   Drop(a,true);Drop(source,true);Drop(b,false);Drop(target,false);
   choose1=Btn("Auswählen …",588,121,128);choose1.Click+=(s,e)=>Choose(true);
   choose2=Btn("Auswählen …",588,206,128);choose2.Click+=(s,e)=>Choose(false);
   var label=Caption("Ausgabe",254);label.Width=110;label.Top=266;
   format=Add(new ComboBox{FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList},144,255,572,32,"");
   format.Top=262;format.Items.AddRange(profiles);format.SelectedIndex=0;
   format.SelectedIndexChanged+=(s,e)=>{
     profile=format.SelectedIndex;ext=extensions[profile];
     if(source.Text!="")SetFolder(true,source.Text);
   };
   start=Btn("Konvertieren",24,260,165);start.BackColor=teal;start.ForeColor=Color.White;
   stop=Btn("Abbrechen",200,260,125);stop.Enabled=false;
   open=Btn("Zielordner öffnen",536,260,180);open.Enabled=false;
   open.Click+=(s,e)=>{if(Directory.Exists(target.Text))Process.Start("explorer.exe",Quote(target.Text));};
   status=Caption("Bereit",318);status.Width=405;
   time=Add(new Label(),433,318,283,24,"");time.TextAlign=ContentAlignment.TopRight;
   bar=Add(new Meter(),24,346,692,16,"");
   current=Add(new Label(),24,373,692,24,"");current.AutoEllipsis=true;
   one=Add(new Meter(),24,399,692,9,"");
   Caption("Verlauf",427);
   log=Add(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White},24,454,692,164,"");
   Design(title);
   Log("Videodateien direkt im Quellordner. Vorhandene Dateien bleiben erhalten.");
   start.Click+=async(s,e)=>await Run();
   stop.Click+=(s,e)=>{cancel=true;stop.Enabled=false;status.Text="Abbruch läuft …";lock(gate){try{if(active!=null)active.Kill();}catch(InvalidOperationException){}}};
   FormClosing+=(s,e)=>{if(checking)e.Cancel=true;else if(running){e.Cancel=true;stop.PerformClick();}};
 }
 void UI(Action a){if(InvokeRequired) Invoke(a); else a();}
 void Log(string msg){UI(()=>log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"   "+msg+Environment.NewLine));}
 static string Quote(string s){return "\""+s+"\"";}
 string Execute(string exe,string args,Action<string> progress){
   var info=new ProcessStartInfo(exe+".exe",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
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
 void Batch(string src,string dst){
   var files=Directory.GetFiles(src).Where(x=>inputs.Contains(Path.GetExtension(x).TrimStart('.')) && !x.EndsWith(".part."+ext,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x).ToArray();
   if(files.Length==0){UI(()=>status.Text="Keine Videodateien gefunden");Log("Keine Videodateien in "+src);return;}
   Directory.CreateDirectory(dst);
   var reserved=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var jobs=new List<Clip>();int skipped=0,failed=0,done=0;
   foreach(string path in files){
     if(cancel)throw new OperationCanceledException();
     UI(()=>status.Text="Prüfe Dateien   "+(jobs.Count+skipped+failed+1)+" / "+files.Length);
     string stem=Path.GetFileNameWithoutExtension(path);
     string dest=Path.Combine(dst,stem+"."+ext);
     if(!reserved.Add(dest)){
       string alt=Path.Combine(dst,Path.GetFileName(path));
       dest=alt+"."+ext;
       int n=2;while(!reserved.Add(dest))dest=alt+"-"+(n++)+"."+ext;
     }
     if(File.Exists(dest)){skipped++;Log("Übersprungen   "+Path.GetFileName(path));continue;}
     try{jobs.Add(Probe(path,dest));}catch(OperationCanceledException){throw;}catch(Exception ex){failed++;Log("Fehler bei "+Path.GetFileName(path)+"   "+ex.Message);}
   }
   double total=jobs.Sum(x=>x.duration),finished=0,encoded=0;
   var clock=Stopwatch.StartNew();
   for(int i=0;i<jobs.Count;i++){
     if(cancel)throw new OperationCanceledException();
     var c=jobs[i];string name=Path.GetFileName(c.path);
     string tmp=Path.Combine(dst,Guid.NewGuid()+".part."+ext);
     Log("Start   "+name+(c.hdr?"   HDR → SDR":""));
     UI(()=>{one.Value=0;current.Text=name;status.Text="Datei "+(i+1)+" von "+jobs.Count;});
     string video="-c:v libx264 -preset veryfast -crf 18";
     string audio="-c:a aac -b:a 192k";
     if(ext=="mov"||ext=="mp4")audio+=" -movflags +faststart";
     if(profile==5)video="-c:v libx265 -preset fast -crf 23 -tag:v hvc1";
     if(ext=="webm"){video="-c:v libvpx-vp9 -row-mt 1 -deadline good -cpu-used 4 -crf 30 -b:v 0";audio="-c:a libopus -b:a 160k -ar 48000 -ac 2";}
     if(ext=="avi"){video="-c:v mpeg4 -q:v 3";audio="-c:a libmp3lame -b:a 192k -ar 48000 -ac 2";}
     string vf="pad=ceil(iw/2)*2:ceil(ih/2)*2";
     if(c.hdr)vf+=",zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=tonemap=mobius:peak=10,zscale=t=bt709:m=bt709:r=tv,format=yuv420p,sidedata=mode=delete";
     try{
       Execute("ffmpeg","-v error -nostdin -nostats -progress pipe:1 -n -i "+Quote(c.path)+" -map 0:V:0 -map 0:a:0? -vf "+Quote(vf)+" -r "+c.rate+" -fps_mode cfr "+video+" -pix_fmt yuv420p "+(c.hdr?"-color_primaries bt709 -color_trc bt709 -colorspace bt709 ":"")+audio+" "+Quote(tmp),line=>{
         long us;if(!line.StartsWith("out_time_us=")||!long.TryParse(line.Substring(12),out us))return;
         if(c.duration<=0){UI(()=>time.Text="Länge unbekannt");return;} double sec=Math.Max(0,Math.Min(c.duration,us/1000000.0));
         double left=clock.Elapsed.TotalSeconds*(total-finished-sec)/Math.Max(.01,encoded+sec);
         UI(()=>{if(cancel)return;
           bar.Value=(int)Math.Min(99,100*(finished+sec)/total);one.Value=(int)Math.Min(100,100*sec/c.duration);
           status.Text=String.Format("Datei {0} von {1}    ·    Gesamt {2} %",i+1,jobs.Count,bar.Value);
           current.Text=one.Value+" %    "+name;
           time.Text=encoded+sec<.5?"Restzeit wird berechnet …":left<1?"Abschluss läuft …":"Noch ca. "+TimeSpan.FromSeconds(Math.Ceiling(left)).ToString("c");
         });
       });
       if(cancel)throw new OperationCanceledException();
       File.Move(tmp,c.dest);done++;encoded+=c.duration;Log("Fertig   "+Path.GetFileName(c.dest));
     }catch(OperationCanceledException){throw;}catch(Exception ex){failed++;Log("Fehler bei "+name+"   "+ex.Message);}
     finally{if(File.Exists(tmp))File.Delete(tmp);}
     finished+=c.duration;
   }
   string summary=done+" erstellt, "+skipped+" übersprungen, "+failed+" Fehler";
   Log(summary);UI(()=>{status.Text=summary;bar.Value=100;one.Value=0;current.Text="";time.Text="Dauer "+clock.Elapsed.ToString(@"hh\:mm\:ss");});
 }
 async Task Run(){
   if(source.Text==""||target.Text==""){MessageBox.Show("Bitte zuerst den Quellordner auswählen.");return;}
   string src=source.Text,dst=target.Text;
   if(String.Equals(Path.GetFullPath(src).TrimEnd('\\'),Path.GetFullPath(dst).TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)){
     MessageBox.Show("Bitte einen separaten Zielordner wählen, damit fertige Videos nicht erneut verarbeitet werden.");return;
   }
   Log(profiles[profile]);
   running=true;cancel=false;update.Enabled=format.Enabled=start.Enabled=choose1.Enabled=choose2.Enabled=false;stop.Enabled=true;
   bar.Value=one.Value=0;time.Text="Restzeit wird berechnet …";current.Text="";Log(src+" → "+dst);
   try{await Task.Run(()=>Batch(src,dst));}
   catch(Exception ex){status.Text=cancel?"Abgebrochen":"Fehler";Log(cancel?"Abgebrochen. Fertige Dateien bleiben erhalten.":ex.Message);current.Text="";}
   finally{running=false;stop.Enabled=false;update.Enabled=format.Enabled=start.Enabled=choose1.Enabled=choose2.Enabled=true;open.Enabled=Directory.Exists(dst);if(!time.Text.StartsWith("Dauer"))time.Text="";}
 }
 [STAThread] static void Main(string[] args){
   Application.EnableVisualStyles();
   var f=new Converter();
   if(args.Length>=3 && args[0]=="--test"){
     f.Shown+=async(s,e)=>{f.Hide();if(args.Length==4)f.format.SelectedIndex=int.Parse(args[3]);f.SetFolder(true,args[1]);f.SetFolder(false,args[2]);await f.Run();Console.WriteLine(f.log.Text);f.Close();};
   }
   Application.Run(f);
 }
}

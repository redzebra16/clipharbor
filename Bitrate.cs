using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Converter {
 int[] rates=new int[6];
 Tile slider,fold;
 int scanId;
 string last="";
 ListBox details;
 Label totalSize;
 class Meta { public string name;public double seconds;public bool audio;public long bytes;}
 List<Meta> items=new List<Meta>();
 string RateText(){return rates[profile]==0?"Auto":(rates[profile]/1000.0).ToString("0.##")+" Mbit/s";}
 void InitRate(){
   slider=Place(new Tile{AccessibleName="Video bitrate"},48,489,448,76);
   slider.draw=(g,t)=>{
     Txt(g,"Video · "+RateText(),2,0,290,24,15,ink,true);
     Txt(g,"Auto     —     100 Mbit/s",293,0,154,24,13,muted);
     int x=(int)(Math.Sqrt(rates[profile]/100000.0)*424);
     Box(g,11,45,424,6,3,edge,edge);
     if(x>0)Box(g,11,45,x,6,3,mint,mint);
     using(var b=new SolidBrush(mint))g.FillEllipse(b,x+2,39,18,18);
   };
   Action<int> change=v=>{rates[profile]=Math.Max(0,Math.Min(100000,v));compression.Invalidate();slider.Invalidate();DisplaySizes();};
   Action<int> move=x=>change((int)Math.Round(1000*Math.Pow(Math.Max(0,Math.Min(424,x-11))/424.0,2))*100);
   slider.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)move(e.X);};
   slider.MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left)move(e.X);};
   slider.PreviewKeyDown+=(s,e)=>{if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)e.IsInputKey=true;};
   slider.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)change(rates[profile]+(e.KeyCode==Keys.Left?-100:100));};
   totalSize=Line(449,15,true);
   details=Place(new ListBox{BorderStyle=BorderStyle.None,IntegralHeight=false,HorizontalScrollbar=true,Font=new Font("Segoe UI",13,GraphicsUnit.Pixel)},564,483,348,98);
   fold=Place(new Tile(),562,595,352,41);
   fold.draw=(g,t)=>{Box(g,1,1,349,38,9,input,t.hot?mint:edge);Txt(g,L("Verlauf")+"   ·   "+last,12,0,298,40,13,ink);Glyph(g,log.Visible?0xE70D:0xE70E,319,11,14,mint);};
   fold.Click+=(s,e)=>{log.Visible=!log.Visible;details.Visible=totalSize.Visible=!log.Visible;log.BringToFront();log.ScrollToCaret();fold.Invalidate();};
   log.Visible=false;log.SetBounds(562,455,352,132);
 }
 void DisplaySizes(){
   int rate=rates[profile];double sum=0;int known=0;
   details.BeginUpdate();details.Items.Clear();
   foreach(var m in items){
     double n=m.seconds*(rate+(m.audio?128:0))*125*1.005;
     if(m.seconds>0){known++;sum+=n;}
     details.Items.Add((rate==0?Bytes(m.bytes):n>0?"≈ "+Bytes((long)n):"?")+"   ·   "+m.name);
   }
   details.EndUpdate();
   totalSize.Text=rate==0?L("Quelle")+"   "+Bytes(items.Sum(m=>m.bytes)):L("Geschätzt")+"   "+(known==0?"—":"≈ "+Bytes((long)sum))+(known<items.Count?"  ("+known+"/"+items.Count+")":"");
 }
 async void ScanRates(){
   int id=++scanId;items.Clear();DisplaySizes();
   if(source.Text==""||toolsDir==null)return;
   string src=source.Text,dst=target.Text,fmt=ext;var chosen=selected;
   try{
     await Task.Delay(150);if(id!=scanId||IsDisposed)return;
     var files=chosen??await Task.Run(()=>Directory.GetFiles(src).Where(x=>inputs.Contains(Path.GetExtension(x).TrimStart('.'))&&!x.EndsWith(".part."+fmt,StringComparison.OrdinalIgnoreCase)).OrderBy(x=>x).ToArray());
     var reserved=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
     foreach(string path in files){
       if(id!=scanId||IsDisposed)return;
       string dest=Path.Combine(dst,Path.GetFileNameWithoutExtension(path)+"."+fmt);
       if(!reserved.Add(dest)){string alt=Path.Combine(dst,Path.GetFileName(path));dest=alt+"."+fmt;int n=2;while(!reserved.Add(dest))dest=alt+"-"+(n++)+"."+fmt;}
       if(File.Exists(dest))continue;
       var m=await Task.Run(()=>ReadMeta(path));
       if(id!=scanId||IsDisposed)return;
       items.Add(m);if(items.Count<10||items.Count%10==0)DisplaySizes();
     }
     if(id==scanId&&!IsDisposed)DisplaySizes();
   }catch(Exception e){if(!IsDisposed&&id==scanId)Log(e.Message);}
 }
 Meta ReadMeta(string path){
   var m=new Meta{name=Path.GetFileName(path),bytes=new FileInfo(path).Length};
   var info=new ProcessStartInfo(Path.Combine(toolsDir,"ffprobe.exe"),"-v error -show_entries stream=codec_type:format=duration -of default=nw=1 "+Quote(path)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
   using(var p=Process.Start(info)){
     var data=p.StandardOutput.ReadToEndAsync();
     if(!p.WaitForExit(20000)){p.Kill();return m;}
     foreach(string line in data.Result.Split('\n')){
       if(line.StartsWith("duration="))double.TryParse(line.Substring(9),NumberStyles.Float,CultureInfo.InvariantCulture,out m.seconds);
       if(line.Trim()=="codec_type=audio")m.audio=true;
     }
   }return m;
 }
}

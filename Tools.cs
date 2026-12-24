using System;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

partial class Converter {
 string toolsDir;
 static readonly string localData=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
 static readonly string winget=Path.Combine(localData,@"Microsoft\WindowsApps\winget.exe");
 static IEnumerable<string> Locations(){
   yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg","bin");
   yield return AppDomain.CurrentDomain.BaseDirectory;
   foreach(string part in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
     string dir=part.Trim().Trim('"');
     if(dir.Length>=3 && dir[1]==':' && dir[2]=='\\')yield return dir;
   }
   yield return Path.Combine(localData,@"Microsoft\WinGet\Links");
   foreach(string root in new[]{localData,Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)}){
     string packages=Path.Combine(root,root==localData?@"Microsoft\WinGet\Packages":@"WinGet\Packages");
     if(!Directory.Exists(packages))continue;
     foreach(string pkg in Directory.GetDirectories(packages,"Gyan.FFmpeg_*"))
       foreach(string dir in Directory.GetDirectories(pkg,"ffmpeg-*"))yield return Path.Combine(dir,"bin");
   }
 }
 static bool Works(string path,string name){
   if(!File.Exists(path))return false;
   try{
     using(var p=Process.Start(new ProcessStartInfo(path,"-version"){CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true})){
       var output=p.StandardOutput.ReadToEndAsync();
       if(!p.WaitForExit(8000)){p.Kill();return false;}
       return p.ExitCode==0 && output.Result.StartsWith(name+" version",StringComparison.OrdinalIgnoreCase);
     }
   }catch(Exception){return false;}
 }
 static string FindTools(){
   return Locations().Distinct(StringComparer.OrdinalIgnoreCase).FirstOrDefault(d=>
     Works(Path.Combine(d,"ffmpeg.exe"),"ffmpeg") && Works(Path.Combine(d,"ffprobe.exe"),"ffprobe"));
 }
 const string installArgs="install --id Gyan.FFmpeg --exact --source winget --scope user --silent --no-upgrade --disable-interactivity";
 static int InstallTools(){
   using(var p=Process.Start(new ProcessStartInfo(winget,installArgs){CreateNoWindow=true,UseShellExecute=false})){
     p.WaitForExit();return p.ExitCode;
   }
 }
 async Task<bool> EnsureTools(){
   if(toolsDir!=null && File.Exists(Path.Combine(toolsDir,"ffmpeg.exe")) && File.Exists(Path.Combine(toolsDir,"ffprobe.exe")))return true;
   checking=true;start.Enabled=preview.Enabled=update.Enabled=settings.Enabled=false;
   status.Text="FFmpeg · "+L("Prüfe …");
   try{
     toolsDir=await Task.Run(()=>FindTools());
     if(toolsDir==null){
       status.Text=L("FFmpeg installieren …");Log(status.Text+" (WinGet)");
       int code=await Task.Run(()=>InstallTools());
       toolsDir=await Task.Run(()=>FindTools());
       if(toolsDir==null)throw new IOException("WinGet 0x"+code.ToString("X8"));
     }
     status.Text=L("Bereit");Log("FFmpeg + FFprobe   ✓");ScanRates();return true;
   }catch(Exception ex){
     toolsDir=null;status.Text="FFmpeg · "+L("Fehler");
     Log(status.Text+"   "+ex.Message+Environment.NewLine+"winget install --id Gyan.FFmpeg --exact"+Environment.NewLine+"https://ffmpeg.org/download.html");
     return false;
   }finally{checking=false;start.Enabled=preview.Enabled=update.Enabled=settings.Enabled=true;}
 }
}


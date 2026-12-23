using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

partial class Converter {
 const string Repo="https://github.com/redzebra16/clipharbor.git";
 static readonly string VersionText=Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
 bool checking;
 static string Git(string args,string dir){
   var info=new ProcessStartInfo("git.exe",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=dir};
   info.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
   info.EnvironmentVariables["GCM_INTERACTIVE"]="never";
   using(var p=Process.Start(info)){
     var output=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
     if(!p.WaitForExit(60000)){p.Kill();throw new TimeoutException("Git antwortet nicht.");}
     if(p.ExitCode!=0)throw new IOException("GitHub nicht erreichbar. Bitte Netzwerk und Git-Zugriff prüfen. "+err.Result.Trim());
     return output.Result.Trim();
   }
 }
 static Version Latest(string tags){
   return Regex.Matches(tags,@"refs/tags/v([0-9]+\.[0-9]+\.[0-9]+)(?=\s|$)").Cast<Match>().Select(m=>new Version(m.Groups[1].Value)).OrderByDescending(v=>v).FirstOrDefault();
 }
 static void Validate(string file,Version version){
   using(var hash=SHA256.Create())
   using(var stream=File.OpenRead(file)){
     string actual=BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","");
     if(!actual.Equals(File.ReadAllText(file+".sha256").Trim(),StringComparison.OrdinalIgnoreCase)||
       AssemblyName.GetAssemblyName(file).Version.ToString(3)!=version.ToString())
       throw new IOException("Updateprüfung fehlgeschlagen. Prüfsumme oder Version stimmt nicht.");
   }
 }
 async Task CheckUpdate(){
   if(checking||running)return;
   checking=true;update.Text=L("Prüfe …");settings.Enabled=update.Enabled=start.Enabled=false;
   string temp=Path.Combine(Path.GetTempPath(),"ClipHarbor-"+Guid.NewGuid().ToString("N"));
   string exe=Application.ExecutablePath,backup=exe+"."+VersionText+".bak",next=exe+"."+Guid.NewGuid()+".new";
   bool installed=false;
   try{
     Directory.CreateDirectory(temp);Log(L("Prüfe …"));
     var version=await Task.Run(()=>Latest(Git("ls-remote --tags --refs "+Repo+" v*",temp)));
     if(version==null){Log("Keine veröffentlichten Versionen gefunden.");return;}
     if(version<=new Version(VersionText)){Log("ClipHarbor v"+VersionText+" "+L("ist aktuell."));return;}
     if(MessageBox.Show(this,"v"+version+"\n"+L("Update installieren und neu starten?"),"ClipHarbor",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     Log("↓ v"+version+" …");
     await Task.Run(()=>{
       Git("clone --quiet --depth 1 --branch v"+version+" --single-branch "+Repo+" update",temp);
       string file=Path.Combine(temp,"update","release","ClipHarbor.exe");
       Validate(file,version);File.Copy(file,next);
     });
     File.Move(exe,backup);
     try{File.Move(next,exe);Process.Start(exe);installed=true;}
     catch{if(File.Exists(exe))File.Move(exe,next);File.Move(backup,exe);throw;}
   }catch(Exception ex){Log(L("Update nicht installiert.")+" "+ex.Message);}
   finally{
     checking=false;update.Text=L("Updates");settings.Enabled=update.Enabled=start.Enabled=true;
     try{
       if(File.Exists(next))File.Delete(next);
       foreach(var path in Directory.GetFiles(temp,"*",SearchOption.AllDirectories))File.SetAttributes(path,FileAttributes.Normal);
       Directory.Delete(temp,true);
     }catch(Exception){Log("Temporäre Updatedateien konnten nicht entfernt werden.");}
     if(installed)Close();
   }
 }
}

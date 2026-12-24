using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Management;
using System.Globalization;
using System.Drawing;
partial class Converter {
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx([In,Out] ulong[] data);
 long prevIdle,prevTime;
 Label[] sensors=new Label[3];
 System.Windows.Forms.Timer monitor=new System.Windows.Forms.Timer{Interval=2500};
 string sensorNamespace;
 string[] ReadSensors(){
   string cpu="—",mem="—",gpu="—",pw="— W",ramW="— W";
   long idle,k,u;
   if(GetSystemTimes(out idle,out k,out u)){
     if(prevTime>0&&k+u>prevTime)cpu=(100.0*(1-(double)(idle-prevIdle)/(k+u-prevTime))).ToString("0")+" %";
     prevTime=k+u;prevIdle=idle;
   }
   ulong[] m=new ulong[8];m[0]=64;
   if(GlobalMemoryStatusEx(m))mem=(m[0]>>32)+" %";
   if(sensorNamespace!=""){
     foreach(string ns in sensorNamespace==null?new[]{@"root\LibreHardwareMonitor",@"root\OpenHardwareMonitor"}:new[]{sensorNamespace}){
       try{
         using(var query=new ManagementObjectSearcher(ns,"SELECT Name, Value FROM Sensor WHERE SensorType='Power'"))
         using(var rows=query.Get()){
           foreach(ManagementObject row in rows){
             string name=Convert.ToString(row["Name"]).ToLowerInvariant();
             if(row["Value"]==null)continue;
             string watts=Convert.ToDouble(row["Value"]).ToString("0.#")+" W";
             if(name.Contains("cpu package"))pw=watts;
             if(name.Contains("dram")||name=="ram")ramW=watts;
           }
           sensorNamespace=ns;break;
         }
       }catch(Exception){sensorNamespace="";}
     }
   }
   string smi=Path.Combine(Environment.SystemDirectory,"nvidia-smi.exe");
   if(File.Exists(smi))try{
     using(var p=Process.Start(new ProcessStartInfo(smi,"--query-gpu=utilization.gpu,power.draw --format=csv,noheader,nounits -i 0"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
       var result=p.StandardOutput.ReadToEndAsync();
       if(!p.WaitForExit(2000))p.Kill();
       else if(p.ExitCode==0){
         var fields=result.Result.Trim().Split(',');double n;
         gpu=(double.TryParse(fields[0],NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n+" %":"—")+"   ·   "+(fields.Length>1&&double.TryParse(fields[1],NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n.ToString("0.#")+" W":"— W");
       }
     }
   }catch(Exception){}
   return new[]{cpu+"   ·   "+pw,mem+"   ·   "+ramW,gpu};
 }
 void InitSensors(){
   for(int i=0;i<3;i++){
     var label=Place(new Label{Text=new[]{"CPU","RAM","GPU 0"}[i],Font=new Font("Segoe UI Semibold",12,GraphicsUnit.Pixel)},738,145+48*i,160,17);
     sensors[i]=Place(new Label{Text="—",Font=new Font("Segoe UI",14,GraphicsUnit.Pixel)},738,161+48*i,180,25);
   }
   monitor.Tick+=async(s,e)=>{
     monitor.Stop();string[] values=await Task.Run(()=>ReadSensors());
     if(IsDisposed||Disposing)return;
     for(int i=0;i<3;i++)sensors[i].Text=values[i];
     monitor.Start();
   };
   Shown+=(s,e)=>{monitor.Interval=200;monitor.Start();monitor.Tick+=(o,a)=>monitor.Interval=2500;};
   Disposed+=(s,e)=>monitor.Dispose();
 }
}

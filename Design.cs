using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class Converter {
 class Meter:Control {
   int value;
   public int Value {get{return value;}set{this.value=value;Invalidate();}}
   public Meter(){DoubleBuffered=true;}
   protected override void OnPaint(PaintEventArgs e){
     using(var b=new SolidBrush(ForeColor))e.Graphics.FillRectangle(b,0,0,Width*value/100,Height);
   }
 }
 Button mode,update;
 Label brand,badge;
 bool dark=true;
 string pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClipHarbor","theme.txt");
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle,int attr,ref int value,int size);
 static Color Hex(string hex){return ColorTranslator.FromHtml("#"+hex);}
 void Design(Label title){
   brand=title; DoubleBuffered=true;
   badge=Add(new Label(),195,21,89,27,"v"+VersionText);badge.TextAlign=ContentAlignment.MiddleCenter;
   update=Btn("Updates prüfen",408,15,155);update.Click+=async(s,e)=>await CheckUpdate();
   mode=Btn("",574,15,142);
   try{dark=!File.Exists(pref)||File.ReadAllText(pref)!="light";}catch(IOException){}
   mode.Click+=(s,e)=>{
     dark=!dark;Theme();
     try{Directory.CreateDirectory(Path.GetDirectoryName(pref));File.WriteAllText(pref,dark?"dark":"light");}
     catch(Exception ex){Log(ex.Message);}
   };
   foreach(var box in new[]{source,target,log}){
     box.BorderStyle=BorderStyle.None;
     if(box!=log){box.Multiline=true;box.WordWrap=false;box.Height=31;box.Font=new Font("Segoe UI",11);}
   }
   log.Font=new Font("Consolas",10);
   start.Text="▶   Konvertieren";
   Theme();
 }
 void Theme(){
   var surface=Hex(dark?"1C2A3F":"FFFFFF");
   var accent=Hex(dark?"59E1C5":"006B60");
   BackColor=Hex(dark?"0E1727":"EDF3F7");ForeColor=Hex(dark?"E8F0FB":"182C42");
   mode.Text=dark?"☀   Hell":"☾   Dunkel";
   foreach(Control c in Controls){
     c.ForeColor=ForeColor;c.BackColor=c is Label?BackColor:surface;
     if(c is Meter){c.ForeColor=accent;c.BackColor=Hex(dark?"293C55":"D6E3EB");}
     var b=c as Button;
     if(b!=null){
       b.FlatAppearance.BorderSize=0;
       b.FlatAppearance.MouseOverBackColor=Hex(dark?"334862":"DCE7F1");
     }
   }
   brand.ForeColor=badge.ForeColor=time.ForeColor=status.ForeColor=accent;
   badge.BackColor=surface;
   start.BackColor=accent;start.ForeColor=dark?BackColor:Color.White;
   start.FlatAppearance.MouseOverBackColor=Hex(dark?"88F4DC":"00564B");
   int val=dark?1:0;DwmSetWindowAttribute(Handle,20,ref val,4);
   Invalidate(true);
 }
}

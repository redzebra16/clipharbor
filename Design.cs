using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class Converter {
 Tile mode,update;
 bool dark=true;
 Color bg,card,input,ink,muted,edge,mint,soft;
 string pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ClipHarbor","theme.txt");
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr handle,int attr,ref int value,int size);
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 static void Box(Graphics g,int x,int y,int w,int h,int r,Color fill,Color stroke,bool dash=false){
   using(var p=new GraphicsPath()){
     int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
     using(var b=new SolidBrush(fill))g.FillPath(b,p);
     using(var pen=new Pen(stroke,1)){if(dash)pen.DashPattern=new float[]{5,5};g.DrawPath(pen,p);}
   }
 }
 static void Txt(Graphics g,string s,int x,int y,int w,int h,int size,Color color,bool bold=false,bool center=false){
   using(var font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
   TextRenderer.DrawText(g,s,font,new Rectangle(x,y,w,h),color,TextFormatFlags.NoPrefix|TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
 }
 static void Glyph(Graphics g,int code,int x,int y,int size,Color color){
   using(var f=new Font("Segoe MDL2 Assets",size,GraphicsUnit.Pixel))
   TextRenderer.DrawText(g,((char)code).ToString(),f,new Rectangle(x,y,size+6,size+6),color,TextFormatFlags.NoPadding|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 }
 class Tile:Button {
   public bool hot,drag;
   public Action<Graphics,Tile> draw;
   public Tile(){SetStyle(ControlStyles.SupportsTransparentBackColor,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
   protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
   protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=false;Invalidate();}
   protected override void OnPaint(PaintEventArgs e){
     var f=(Converter)Parent;
     if(f.backdrop!=null){
       e.Graphics.DrawImageUnscaled(f.backdrop,-Left,-Top);
       if(Top>80)using(var brush=new SolidBrush(Color.FromArgb(f.dark?212:220,f.card)))e.Graphics.FillRectangle(brush,ClientRectangle);
     }
     e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;draw(e.Graphics,this);
     if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,new Rectangle(4,4,Width-8,Height-8),ForeColor,BackColor);
   }
 }
 class Meter:Control {
   int value;
   public int Value{get{return value;}set{this.value=value;Invalidate();}}
   public Meter(){SetStyle(ControlStyles.SupportsTransparentBackColor,true);DoubleBuffered=true;}
   protected override void OnPaint(PaintEventArgs e){
     var f=(Converter)Parent;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
     if(Height<20){
       Box(g,1,1,Width-2,6,3,f.edge,f.edge);
       if(value>0)Box(g,1,1,Math.Max(6,(Width-2)*value/100),6,3,f.mint,f.mint);
       return;
     }
     using(var p=new Pen(f.edge,10)){
       g.DrawEllipse(p,8,8,128,128);p.Color=f.mint;p.StartCap=p.EndCap=LineCap.Round;
       if(value>0)g.DrawArc(p,8,8,128,128,-90,3.6f*value);
     }
     Txt(g,value+"%",0,42,144,42,32,f.ink,true,true);Txt(g,L("Gesamt"),0,84,144,20,13,f.muted,false,true);
   }
 }
 T Place<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
 Label Line(int y,int size,bool bold){
   return Place(new Label{TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true,UseMnemonic=false,Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel)},564,y,340,25);
 }
 Tile ActionButton(string text,int x,int y,int w,int h,int icon){
   var b=Place(new Tile{Text=text,AccessibleName=text},x,y,w,h);
   b.draw=(g,t)=>{
     bool primary=t==start||t==stop;
     Color fill=primary?(t==stop?C("FF8989"):mint):(t.hot&&t.Enabled?soft:input);
     Color fg=primary?(dark||t==stop?C("092021"):Color.White):t.Enabled?ink:muted;
     if(primary&&t.hot)fill=ControlPaint.Light(fill,.12f);
     Box(g,1,1,w-3,h-3,10,fill,primary?fill:t.hot?mint:edge);
     int left=t==mode||t==settings?9:primary?25:10;
     Glyph(g,t==mode?(dark?0xE706:0xE708):icon,left,(h-24)/2,18,fg);
     if(t!=mode&&t!=settings)Txt(g,t.Text,34,0,w-42,h,primary?16:14,fg,true,true);
   };return b;
 }
 bool Accept(string[] paths,bool src){
   return !running && paths!=null && paths.Length>0 && ((paths.Length==1&&Directory.Exists(paths[0]))||
     (src&&paths.All(p=>File.Exists(p)&&inputs.Contains(Path.GetExtension(p).TrimStart('.')))));
 }
 void Receive(string[] paths,bool src){
   if(!Accept(paths,src))return;
   if(Directory.Exists(paths[0]))SetFolder(src,paths[0]);
   else{
     SetFolder(true,Path.GetDirectoryName(paths[0]));selected=paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
     Log(selected.Length+" "+L("Videos ausgewählt"));source.Invalidate();ScanRates();
   }
 }
 Tile Folder(bool src,int y,int h){
   var t=Place(new Tile{AllowDrop=true,AccessibleName=src?L("Quelle"):L("Zielordner")},48,y,448,h);
   t.Click+=(s,e)=>Choose(src);
   t.DragEnter+=(s,e)=>{
     t.drag=Accept(e.Data.GetData(DataFormats.FileDrop) as string[],src);
     e.Effect=t.drag?DragDropEffects.Copy:DragDropEffects.None;t.Invalidate();
   };
   t.DragLeave+=(s,e)=>{t.drag=false;t.Invalidate();};
   t.DragDrop+=(s,e)=>{t.drag=false;Receive(e.Data.GetData(DataFormats.FileDrop) as string[],src);t.Invalidate();};
   t.draw=(g,b)=>{
     bool active=b.drag||b.hot&&b.Enabled;
     Box(g,1,1,445,h-3,13,b.drag?ControlPaint.Light(soft,.2f):active?soft:src?soft:input,active||src?mint:edge,src&&!active);
     if(src){
       Glyph(g,0xE898,209,7,24,mint);
       string main=selected!=null?(selected.Length==1?Path.GetFileName(selected[0]):selected.Length+" "+L("Videos ausgewählt")):b.Text==""?L("Videos oder Ordner hier ablegen"):new DirectoryInfo(b.Text).Name;
       Txt(g,b.drag?L("Jetzt loslassen"):main,15,37,418,28,18,ink,true,true);
       Txt(g,b.Text==""?L("oder klicken, um einen Ordner auszuwählen"):b.Text,18,66,412,24,14,muted,false,true);
     }else{
       Glyph(g,0xE8B7,14,18,21,mint);
       Txt(g,b.drag?L("Jetzt loslassen"):b.Text==""?L("Zielordner hier ablegen"):b.Text,54,8,340,23,14,ink,true);
       Txt(g,automatic?L("Automatisch im Unterordner")+" "+ext.ToUpperInvariant():L("Eigenes Zielverzeichnis"),54,31,345,20,13,muted);
       Glyph(g,0xE76C,407,20,15,muted);
     }
   };return t;
 }
 readonly int[] sizes=new int[6],levels=new int[6],widths={0,3840,2560,1920,1280,854,640},heights={0,2160,1440,1080,720,480,360};
 Tile resolution,compression,preview;
 static string Bytes(long bytes){
   string[] units={"B","KB","MB","GB","TB"};int n=0;double v=bytes;
   while(v>=1000&&n<4){v/=1000;n++;}return v.ToString("0.##")+" "+units[n];
 }
 static string Sizes(long a,long b){
   return Bytes(a)+" → "+Bytes(b)+(a==0?"":"  ("+(100.0*b/a-100).ToString("+0.#;-0.#;0")+" %)");
 }
 string Option(bool res,int i){
   if(res)return i==0?L("Originalauflösung"):widths[i]+" × "+heights[i];
   return L(new[]{"Hohe Qualität","Ausgewogen","Stark komprimiert"}[i]);
 }
 string Choice(bool res){if(!res&&rates[profile]>0)return RateText();return Option(res,(res?sizes:levels)[profile]);}
 Tile Picker(bool res,int x){
   var t=Place(new Tile(),x,441,219,43);
   t.draw=(g,b)=>{
     Box(g,1,1,216,40,9,input,b.hot?mint:edge);
     Glyph(g,res?0xE7F4:0xE9A9,8,10,16,mint);
     Txt(g,Choice(res),35,0,155,42,13,ink,true);Glyph(g,0xE70D,187,12,13,muted);
   };
   t.Click+=(s,e)=>{
     var m=new ContextMenuStrip{ShowImageMargin=false,Font=Font};
     m.Items.Add(res?L("Auflösung"):L("Kompression")).Enabled=false;
     for(int i=0;i<(res?widths.Length:3);i++){
       int j=i;var item=m.Items.Add(Option(res,i));
       item.Click+=(o,a)=>{(res?sizes:levels)[profile]=j;if(!res)rates[profile]=0;ResetProgress();};
     }
     m.Closed+=(o,a)=>BeginInvoke(new Action(m.Dispose));m.Show(t,0,t.Height);
   };return t;
 }
 void Design(){
   Text="ClipHarbor   v"+VersionText+"";Font=new Font("Segoe UI",10);DoubleBuffered=true;
   AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(960,676);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   tags=ActionButton(L("Medieninfos"),454,20,200,42,0xE70F);tags.Click+=(s,e)=>EditTags();
   update=ActionButton(L("Updates"),666,20,160,42,0xE72C);update.Click+=async(s,e)=>await CheckUpdate();
   settings=ActionButton(L("Einstellungen"),835,20,46,42,0xE713);settings.Click+=(s,e)=>LanguageDialog(false);
   mode=ActionButton(L("Design wechseln"),890,20,46,42,0);
   try{dark=!File.Exists(pref)||File.ReadAllText(pref)!="light";}catch(IOException){}
   mode.Click+=(s,e)=>{dark=!dark;Theme();try{Directory.CreateDirectory(Path.GetDirectoryName(pref));File.WriteAllText(pref,dark?"dark":"light");}catch(Exception ex){Log(ex.Message);}};
   choose1=source=Folder(true,141,100);choose2=target=Folder(false,279,62);
   format=Place(new Tile{AccessibleName=L("Ausgabeformat")},48,382,448,54);
   format.draw=(g,t)=>{
     Box(g,1,1,445,51,10,input,t.hot?mint:edge);
     Glyph(g,0xE714,14,14,20,mint);Txt(g,t.Text,54,0,344,52,15,ink,true);Glyph(g,0xE70D,407,17,15,muted);
   };
   format.Click+=(s,e)=>{
     var m=new ContextMenuStrip{ShowImageMargin=false,Font=Font,BackColor=input,ForeColor=ink};
     for(int i=0;i<profiles.Length;i++){int j=i;var item=m.Items.Add(profiles[i]);item.AutoSize=false;item.Size=new Size(445,36);item.Click+=(o,a)=>SelectProfile(j);}
     m.Closed+=(o,a)=>BeginInvoke(new Action(m.Dispose));m.Show(format,0,format.Height);
   };
   resolution=Picker(true,48);compression=Picker(false,277);
   start=ActionButton(L("Konvertieren"),48,579,254,51,0xE768);
   stop=ActionButton(L("Abbrechen"),48,579,254,51,0xE71A);stop.Visible=false;stop.Enabled=false;
   open=ActionButton(L("Ziel öffnen"),314,579,182,51,0xE8B7);
   open.Click+=(s,e)=>{if(Directory.Exists(target.Text))System.Diagnostics.Process.Start("explorer.exe",Quote(target.Text));};
   bar=Place(new Meter(),569,143,144,144);status=Line(291,16,true);time=Line(319,14,false);current=Line(356,13,false);
   one=Place(new Meter(),566,390,336,9);
   log=Place(new TextBox{ReadOnly=true,Multiline=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,Font=new Font("Segoe UI",14,GraphicsUnit.Pixel)},566,495,336,132);
   preview=ActionButton(L("Größe schätzen"),733,97,186,40,0xE8EF);preview.Click+=async(s,e)=>await Run(true);
   Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);InitRate();InitSensors();SelectProfile(0);Theme();RefreshLanguage();Disposed+=(s,e)=>{if(backdrop!=null)backdrop.Dispose();};
 }
 void AppendLog(string msg){
   last=msg.Replace(Environment.NewLine," ");fold.Invalidate();
   log.AppendText(DateTime.Now.ToString("HH:mm")+"   ");
   log.AppendText(msg+Environment.NewLine+Environment.NewLine);log.SelectionStart=log.TextLength;log.ScrollToCaret();
 }
 void Theme(){
   bg=C(dark?"0B1019":"EFF3F8");card=C(dark?"141C29":"FFFFFF");input=C(dark?"1C2737":"F4F7FA");
   ink=C(dark?"F0F5FD":"182635");muted=C(dark?"A3B4C9":"52647A");edge=C(dark?"2B394B":"D9E1E9");
   mint=C(dark?"50E1C0":"007960");soft=C(dark?"112D31":"E6F7F1");
   BackColor=bg;ForeColor=ink;Bokeh();
   foreach(Control c in Controls){c.BackColor=c is Tile||c is Label||c is Meter?Color.Transparent:card;c.ForeColor=c==current||c==time?muted:ink;}
   log.SelectionStart=log.TextLength;log.SelectionLength=0;
   int val=dark?1:0;DwmSetWindowAttribute(Handle,20,ref val,4);Invalidate(true);
 }
 Bitmap backdrop;
 void Bokeh(){
   if(backdrop!=null)backdrop.Dispose();
   backdrop=new Bitmap(960,676);
   using(var g=Graphics.FromImage(backdrop)){
     g.Clear(bg);g.SmoothingMode=SmoothingMode.AntiAlias;
     var colors=new[]{C("13CFB9"),C("4F89FF"),C("9570FF"),C("53DFEE")};
     Action<int,int,int,int,int,float> light=(x,y,r,k,a,focus)=>{
       using(var path=new GraphicsPath()){
         path.AddEllipse(x-r,y-r,r*2,r*2);
         using(var brush=new PathGradientBrush(path)){
           var blend=new ColorBlend(5);
           var color=colors[k];
           blend.Colors=new[]{Color.FromArgb(a,color),Color.FromArgb(a*8/10,color),Color.FromArgb(a,color),Color.FromArgb(a/3,color),Color.FromArgb(0,color)};
           blend.Positions=new[]{0f,focus*.5f,focus,focus+(1-focus)*.55f,1f};
           blend.Colors=blend.Colors.Reverse().ToArray();blend.Positions=blend.Positions.Reverse().Select(v=>1f-v).ToArray();brush.InterpolationColors=blend;g.FillPath(brush,path);
         }
       }
     };
     light(46,8,425,0,66,.08f);light(680,35,440,2,70,.09f);
     light(550,530,380,1,65,.1f);light(925,620,340,0,70,.1f);
     var rnd=new Random(42);
     for(int i=0;i<58;i++){
       int x=rnd.Next(-30,990),y=rnd.Next(-40,710);
       light(x,y,rnd.Next(18,96),rnd.Next(4),rnd.Next(26,63),i%3==0?.79f:.48f);
     }
     light(382,8,72,3,54,.68f);light(478,67,48,1,68,.76f);light(534,22,22,0,80,.72f);
     light(628,78,94,2,60,.53f);light(684,19,34,3,45,.64f);
   }
 }
 protected override void OnPaint(PaintEventArgs e){
   if(backdrop==null)return;
   base.OnPaint(e);Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   g.DrawImageUnscaled(backdrop,0,0);
   Color panel=Color.FromArgb(dark?212:220,card);
   g.DrawIcon(Icon,new Rectangle(24,20,42,42));

   Txt(g,"ClipHarbor",79,16,156,48,27,ink,true);
   Box(g,228,28,68,25,10,soft,soft);Txt(g,"v"+VersionText,228,28,68,25,13,mint,true,true);
   Box(g,24,84,496,568,18,panel,edge);Box(g,540,84,396,339,18,panel,edge);Box(g,540,440,396,212,18,panel,edge);
   Txt(g,L("Quelle"),49,102,420,34,19,ink,true);
   Txt(g,L("Zielordner"),49,246,300,30,16,ink,true);
   Txt(g,L("Ausgabeformat"),49,348,300,30,16,ink,true);

   Txt(g,L("Fortschritt"),566,102,164,32,19,ink,true);
   
   
 }
}







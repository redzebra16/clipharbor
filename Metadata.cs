using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
partial class Converter {
 Tile tags;
 Dictionary<string,string[]> edits=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
 static readonly string[] keys={"title","description","artist","date","genre","album","copyright"};
 void EditTags(){
   var files=new string[0];
   try{files=selected??Directory.GetFiles(source.Text).Where(x=>inputs.Contains(Path.GetExtension(x).TrimStart('.'))).OrderBy(x=>x).ToArray();}catch(Exception ex){if(source.Text!="")Log(ex.Message);}
   var draft=edits.ToDictionary(p=>p.Key,p=>p.Value.ToArray(),StringComparer.OrdinalIgnoreCase);
   using(var d=new Form{Text=L("Medieninfos")+" · Plex",ClientSize=new Size(580,620),BackColor=card,ForeColor=ink,Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
     var scope=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=input,ForeColor=ink};
     scope.SetBounds(24,18,532,32);scope.Items.Add(L("Alle Dateien"));scope.Items.AddRange(files);d.Controls.Add(scope);
     var fields=new TextBox[7];int y=66;
     var labels=new[]{L("Titel")+"   {file}",L("Beschreibung"),L("Ersteller"),L("Datum")+"   YYYY-MM-DD",L("Genre"),L("Album"),"Copyright"};
     for(int i=0;i<7;i++){
       var label=new Label{Text=labels[i],ForeColor=muted};label.SetBounds(24,y,532,21);d.Controls.Add(label);
       var box=fields[i]=new TextBox{Multiline=i==1,BackColor=input,ForeColor=ink,BorderStyle=BorderStyle.FixedSingle,MaxLength=i==1?1800:140,ScrollBars=i==1?ScrollBars.Vertical:ScrollBars.None};
       box.SetBounds(24,y+22,532,i==1?74:27);d.Controls.Add(box);y+=i==1?103:58;
     }
     string active=null;
     Action save=()=>{if(active!=null)draft[active]=fields.Select(b=>b.Text.Trim()).ToArray();};
     scope.SelectedIndexChanged+=(s,e)=>{save();active=scope.SelectedIndex==0?"":files[scope.SelectedIndex-1];string[] vals;draft.TryGetValue(active,out vals);for(int i=0;i<7;i++)fields[i].Text=vals==null?"":vals[i];};
     scope.SelectedIndex=0;
     var hint=new Label{Text=L("Leer lassen zum Beibehalten")+"   ·   Plex: MP4 / MOV",ForeColor=muted};hint.SetBounds(24,521,536,32);d.Controls.Add(hint);
     var ok=new Button{Text=L("Übernehmen"),FlatStyle=FlatStyle.Flat,BackColor=mint,ForeColor=dark?bg:Color.White,DialogResult=DialogResult.OK};ok.SetBounds(24,561,260,40);d.Controls.Add(ok);
     var no=new Button{Text=L("Abbrechen"),FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};no.SetBounds(296,561,260,40);d.Controls.Add(no);d.CancelButton=no;
     if(d.ShowDialog(this)!=DialogResult.OK)return;save();
     edits=draft.Where(p=>p.Value.Any(x=>x!="")).ToDictionary(p=>p.Key,p=>p.Value,StringComparer.OrdinalIgnoreCase);
     tags.Text=L("Medieninfos")+(edits.Count>0?" ✓":"");
   }
 }
 static string Arg(string s){
   var b=new StringBuilder("\"");int slash=0;
   foreach(char ch in s){
     if(ch=='\\'){slash++;continue;}
     b.Append('\\',ch=='"'?2*slash+1:slash);b.Append(ch);slash=0;
   }
   return b.Append('\\',2*slash).Append('"').ToString();
 }
 string Metadata(string path){
   string[] all,oneFile;edits.TryGetValue("",out all);edits.TryGetValue(path,out oneFile);
   var cmd=new StringBuilder();
   for(int i=0;i<keys.Length;i++){
     string v=oneFile==null?"":oneFile[i];if(string.IsNullOrEmpty(v)&&all!=null)v=all[i];if(string.IsNullOrEmpty(v))continue;
     v=v.Replace("{file}",Path.GetFileNameWithoutExtension(path));
     foreach(var key in i==1?new[]{"description","synopsis","comment"}:new[]{keys[i]})cmd.Append(" -metadata ").Append(Arg(key+"="+v));
   }
   return cmd.ToString();
 }
}

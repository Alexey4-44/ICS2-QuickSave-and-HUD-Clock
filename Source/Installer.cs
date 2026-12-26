using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using static Engine;

class Installer:Form {
 [STAThread] static void Main(){
  Application.EnableVisualStyles();
  Application.SetCompatibleTextRenderingDefault(false);
  bool first;
  using(var mutex=new System.Threading.Mutex(true,@"Local\ICS2QuickSaveInstaller",out first))
   if(first)Application.Run(new Installer());
 }
 Button language,browse,install,update,remove,backups;
 TextBox path;
 string version="?",status="",detail="";
 int accent=Theme.Mint;
 T Put<T>(T c,int x,int y,int w,int h) where T:Control{
  c.SetBounds(x,y,w,h);Controls.Add(c);return c;
 }
 Button Btn(int x,int y,int w,int h,int kind,Action act){
  var b=Put(new ArtButton{Kind=kind,FlatStyle=FlatStyle.Flat,BackColor=Theme.C(Theme.Base),Cursor=Cursors.Hand},x,y,w,h);
  b.FlatAppearance.BorderSize=0;
  b.Click+=(s,e)=>{try{act();}catch(Exception ex){Error(ex);}};
  return b;
 }
 protected override void OnPaint(PaintEventArgs e){Theme.Draw(e.Graphics,status,detail,accent);}
 void Error(Exception ex){MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 Installer(){
  Ru=Array.IndexOf(new[]{"ru","uk","be"},System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)>=0;
  Text="QuickSave + HUD Clock   /   2.6.3 Beta";
  DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
  StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(740,570);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  BackColor=Theme.C(Theme.Base);ForeColor=Color.WhiteSmoke;
  Font=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel);
  language=Btn(649,21,61,34,0,()=>{Ru=!Ru;RefreshState();});
  path=Put(new TextBox{ReadOnly=true,BackColor=Theme.C(Theme.Panel),ForeColor=Color.White,BorderStyle=BorderStyle.None,Multiline=true,ScrollBars=ScrollBars.Vertical},44,331,512,63);
  browse=Btn(582,340,128,46,0,Choose);
  install=Btn(30,429,271,50,1,()=>Change(false));
  update=Btn(30,429,271,50,1,()=>Change(false));
  remove=Btn(30,429,271,50,2,()=>Change(true));
  backups=Btn(314,429,396,50,0,()=>{System.Diagnostics.Process.Start("explorer.exe","\""+Home+"\"");});
  RefreshState();
  Shown+=delegate{try{path.Text=Detect()??"";RefreshState();}catch(Exception ex){Error(ex);}};
 }
 void Choose(){
  using(var d=new FolderBrowserDialog{Description=L("Выбери папку игры или Managed","Choose the game folder or Managed"),ShowNewFolderButton=false}){
   if(d.ShowDialog()!=DialogResult.OK)return;
   var file=Find(d.SelectedPath);
   if(file==null)throw new IOException(L("DLL не найдена. Выбери папку Managed.","DLL not found. Select the Managed folder."));
   path.Text=file;RefreshState();
  }
 }
 void RefreshState(){
  language.Text=Ru?"EN":"RU";
  browse.Text=L("Обзор…","Browse…");
  install.Text=L("Установить мод","Install mod");update.Text=L("Обновить мод","Update mod");remove.Text=L("Удалить мод","Uninstall mod");
  backups.Text=L("Открыть резервные копии","Open backups");backups.Enabled=Directory.Exists(Home);
  install.Enabled=update.Enabled=remove.Enabled=false;
  version="?";
  var exists=File.Exists(path.Text);
  if(exists)version=Engine.Version(File.ReadAllBytes(path.Text));
  bool known=version!="?",clean=version=="Steam",older=known&&!clean&&version!=Current;
  install.Visible=clean||!known;install.Enabled=clean;
  update.Visible=update.Enabled=older;
  remove.Visible=remove.Enabled=known&&!clean;
  remove.SetBounds(older?260:30,429,older?164:271,50);
  update.Width=218;
  backups.SetBounds(older?436:314,429,older?274:396,50);
  accent=!known?0xffa7a6:older?Theme.Amber:Theme.Mint;
  status=!exists?L("Файл игры не найден","Game file not found"):!known?L("Неподдерживаемая DLL","Unsupported DLL"):clean?L("Игра готова к установке мода","Ready to install"):older?L("Доступно обновление до 2.5.3","Update available to 2.5.3"):L("QuickSave 2.5.3 установлен","QuickSave 2.5.3 installed");
  detail=!exists?L("Выбери папку игры или Managed. Проверь, есть ли в ней файл Assembly-CSharp.dll.","Select the game folder or Managed. Check that Assembly-CSharp.dll is present."):!known?L("Изменения заблокированы. Нужна поддерживаемая сборка Steam 1.2.5.","Changes blocked. A supported Steam 1.2.5 build is required."):clean?L("Закрой игру. Установщик создаст копию оригинального файла и текущего сохранения, если оно есть.","Close the game. The installer will back up the original file and your current save, if present."):older?L("Сейчас установлена версия ","Installed version: ")+version+L(". Закрой игру перед обновлением или удалением.",". Close the game before updating or uninstalling."):L("Запусти игру через Steam. При удалении мода установщик вернёт исходный файл игры и оставит текущий прогресс.","Launch the game via Steam. Uninstalling restores the original game file and keeps your current progress.");
  Invalidate(true);
 }
 void Change(bool uninstall){
  string original=null;
  if(version!="Steam"&&version!="1"){
   original=Backup(path.Text);
   if(original==null){
    MessageBox.Show(L("Выбери резервную копию оригинальной Assembly-CSharp.dll из Steam 1.2.5. Без неё операция невозможна.","Choose your original Steam 1.2.5 Assembly-CSharp.dll backup to proceed."));
    using(var d=new OpenFileDialog{Filter="DLL / backup|*.dll;*.bak|All|*.*"}){
     if(d.ShowDialog()!=DialogResult.OK)return;
     original=d.FileName;
    }
   }
  }
  var question=uninstall?L("Вернуть оригинальную DLL? Прогресс останется текущим.","Restore the original DLL and keep current progress?"):L("Установить QuickSave 2.5.3?","Install QuickSave 2.5.3?");
  if(MessageBox.Show(this,question+"\n\n"+path.Text,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  UseWaitCursor=true;
  try{
   var dir=Apply(path.Text,version,original,uninstall);
   MessageBox.Show(this,(uninstall?L("Мод удалён.","Mod removed."):L("Мод установлен. Запусти игру через Steam.","Mod installed. Launch the game in Steam."))+"\n\n"+dir,Text);
  }finally{UseWaitCursor=false;RefreshState();}
 }
}

sealed class ArtButton : Button {
 public int Kind;
 bool hover,pressed;
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=pressed=false;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  // Fill the entire native button surface before painting rounded corners.
  var g=e.Graphics;
  g.Clear(Theme.C(Theme.Base));
  if(Top<150){
   var saved=g.Save();
   try{
    g.TranslateTransform(-Left,-Top);
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    Theme.Skyline(g);
   }finally{g.Restore(saved);}
  }
  Theme.Button(e.Graphics,Width,Height,Text,Kind,Enabled,hover,pressed,Focused&&ShowFocusCues);
 }
}

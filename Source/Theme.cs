using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using static Engine;

static class Theme {
 public static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
 public const int Base=0x10151e, Panel=0x19212d, Mint=0x5ce4c7, Amber=0xffc054, White=0xf5f6f9, Muted=0xabb8ca;
 static void Rect(Graphics g,int c,int x,int y,int w,int h){
  using(var brush=new SolidBrush(C(c)))g.FillRectangle(brush,x,y,w,h);
 }
 static void Box(Graphics g,int c,int x,int y,int w,int h,int r=10){
  using(var path=new GraphicsPath())using(var brush=new SolidBrush(C(c))){
   int d=r*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
   path.CloseFigure();g.FillPath(brush,path);
  }
 }
 static void Txt(Graphics g,string s,int x,int y,int w,int h,int size,int color,bool bold=false,bool center=false){
  using(var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(C(color)))using(var fmt=new StringFormat()){
   fmt.Alignment=center?StringAlignment.Center:StringAlignment.Near;
   fmt.LineAlignment=StringAlignment.Center;
   g.DrawString(s,f,b,new RectangleF(x,y,w,h),fmt);
  }
 }
 internal static void Skyline(Graphics g){
  using(var b=new LinearGradientBrush(new Rectangle(0,0,740,151),C(0x142337),C(0x256477),90f))g.FillRectangle(b,0,0,740,150);
  Random rand=new Random(42);
  for(int i=0;i<57;i++)Rect(g,0x81bfcb,rand.Next(345,738),rand.Next(4,92),2,2);
  for(int y=-32;y<=32;y+=2){
   int w=(int)Math.Sqrt(1024-y*y);
   if(y<4||y%6==0)Rect(g,y<0?0xffda8d:0xff9e66,563-w,60+y,w*2,2);
  }
  for(int k=0;k<2;k++)for(int x=350;x<740;){
   int w=rand.Next(6,15)*3,top=rand.Next(46,112)+k*26;
   int c=k==1?Base:0x183044;
   if(rand.Next(3)==0){Rect(g,c,x+6,top-7,10,8);Rect(g,c,x+10,top-23,2,22);Rect(g,0xff8266,x+10,top-25,2,2);}
   Rect(g,c,x,top,w,150-top);
   for(int i=x+4;i<x+w-4;i+=7)for(int j=top+6;j<145;j+=8)
    if(rand.Next(4)==1)Rect(g,rand.Next(4)==1?Amber:0x43979a,i,j,3,4);
   x+=w+rand.Next(1,6);
  }
  using(var shade=new LinearGradientBrush(new Rectangle(0,0,525,150),C(Base),Color.FromArgb(0,C(Base)),0f)){
   shade.Blend=new Blend{Factors=new float[]{0,0,1},Positions=new float[]{0,.62f,1}};
   g.FillRectangle(shade,0,0,524,150);
  }
  Txt(g,"INTERNET CAFE SIMULATOR 2",30,17,360,24,13,Mint,true);
  Txt(g,"QuickSave",27,42,340,48,40,White,true);
  Txt(g,"+ HUD Clock",28,86,350,40,30,Amber,true);
  Rect(g,0x30404c,0,149,740,1);
 }
 public static void Draw(Graphics g,string status,string detail,int accent){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  g.Clear(C(Base));Skyline(g);
  Box(g,Panel,30,170,680,103);
  Box(g,accent,48,192,12,12,6);
  Txt(g,status,69,181,624,32,19,accent,true);
  Txt(g,detail,69,214,618,48,15,0xcad4e1);
  Txt(g,L("Файл игры","Game file"),30,289,310,26,16,White,true);
  Txt(g,"STEAM   /   1.2.5",565,289,145,26,13,Muted,true,true);
  Box(g,0x344051,30,321,536,84);Box(g,Panel,31,322,534,82);
  Rect(g,0x293342,30,499,680,1);
  Box(g,0x263243,30,521,38,27,5);Txt(g,"F5",30,521,38,27,14,White,true,true);
  Txt(g,L("Сохранить","Quick save"),76,519,115,30,14,Muted);
  Box(g,0x263243,190,521,38,27,5);Txt(g,"F6",190,521,38,27,14,White,true,true);
  Txt(g,L("Часы","Clock"),236,519,100,30,14,Muted);
  Txt(g,L("Установщик 2.6.3 Beta    /    Мод 2.5.3","Installer 2.6.3 Beta    /    Mod 2.5.3"),380,519,330,30,14,Muted,false,true);
 }
 public static void Button(Graphics g,int w,int h,string text,int kind,bool enabled,bool over,bool down,bool focus){
  g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  int fill=kind==1?Amber:kind==2?0x39232e:0x253142;
  int fg=kind==1?Base:kind==2?0xffa7a6:White;
  if(!enabled){fill=0x1a212c;fg=0x8995a6;}
  else if(over||down)fill=kind==1?(down?0xeaa441:0xffd381):kind==2?0x56303d:0x38475c;
  if(focus)Box(g,Mint,0,0,w,h,9);
  int d=focus?2:0;
  Box(g,fill,d,d,w-d*2,h-d*2,8);
  Txt(g,text,0,down?1:0,w,h,kind==1?17:14,fg,true,true);
 }
}

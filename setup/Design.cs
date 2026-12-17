using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Collections.Generic;

internal static class Design {
 internal const string Name="Private Magic Chests (No More Communism)";
 internal const int W=664,H=404;
 internal static Color Col(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 internal static readonly Color Bg=Col(0x101c23),Gold=Col(0xf5c679),Ink=Col(0xfff6df),Teal=Col(0x7ae1bd),Soft=Col(0xb2c5cd);
 static void Box(Graphics g,Color c,float x,float y,float w,float h,float r=0){
  if(w<=0 || h<=0)return;
  using(var b=new SolidBrush(c)){
   if(r==0){g.FillRectangle(b,x,y,w,h);return;}
   using(var p=new GraphicsPath()){
    float d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
    p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();g.FillPath(b,p);
   }
  }
 }
 static void Shape(Graphics g,Color color,params float[] xs){
  PointF[] a=new PointF[xs.Length/2];for(int i=0;i<a.Length;i++)a[i]=new PointF(xs[2*i],xs[2*i+1]);
  using(var b=new SolidBrush(color))g.FillPolygon(b,a);
 }
 static void Line(Graphics g,Color c,float w,params float[] pts){
  PointF[] a=new PointF[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new PointF(pts[2*i],pts[2*i+1]);
  using(var pen=new Pen(c,w){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLines(pen,a);
 }
 static void Dot(Graphics g,Color c,float x,float y,float r){
  using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
 }
 static void Text(Graphics g,string text,Color color,float size,float x,float y,float w,float h,bool bold=false,bool center=false,bool serif=false,bool path=false){
  bool win=Environment.OSVersion.Platform==PlatformID.Win32NT;
  g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  using(var font=new Font(serif?(win?"Georgia":"Liberation Serif"):(win?"Segoe UI":"Liberation Sans"),size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var b=new SolidBrush(color))
  using(var f=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=path?StringTrimming.EllipsisPath:StringTrimming.EllipsisCharacter})
   g.DrawString(text,font,b,new RectangleF(x,y,w,h),f);
 }
 static void Pine(Graphics g,Random r,Color color,float x,float y,float h){
  float w=h*(0.133f+r.Next(5)*0.01f);
  Box(g,color,x-w*.06f,y-h*.86f,w*.12f,h*.86f);
  for(int j=0;j<12;j++){
   float k=j/12f,t=y-h+k*h*.85f;
   float a=w*(.15f+.85f*k)*(float)(.7+r.NextDouble()*.45);
   Shape(g,color,x,t,x+a,t+h*.2f,x,t+h*.155f,x-a,t+h*.19f);
  }
 }
 static void Turret(Graphics g,float x,float y,float w,Color c){
  Box(g,c,x-w/2,y,w,143-y);
  Box(g,c,x-w*.59f,y-2,w*1.18f,4);
  Shape(g,c,x-w*.75f,y-2,x-w*.35f,y-w*.78f,x,y-w*2.35f,x+w*.35f,y-w*.78f,x+w*.75f,y-2);
  Line(g,c,.8f,x,y-w*2.3f,x,y-w*2.85f);
  Shape(g,c,x,y-w*2.85f,x+w*.85f,y-w*2.7f,x,y-w*2.55f);
  for(int i=0;i<2;++i)Box(g,Gold,x-w*.2f+i*w*.33f,y+4,1.3f,3.8f);
 }
 internal static Bitmap Banner(int width){
  var img=new Bitmap(width,(int)Math.Ceiling(width*188f/W));
  using(var g=Graphics.FromImage(img)){
   g.ScaleTransform((float)width/W,(float)width/W);g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var b=new LinearGradientBrush(new Rectangle(0,0,W,188),Col(0x102336),Col(0x68b4ae),90f))g.FillRectangle(b,0,0,W,189);
   var rng=new Random(129);
   for(int i=0;i<140;i++)Dot(g,Color.FromArgb(rng.Next(55,204),Ink),rng.Next(W),rng.Next(100),rng.Next(2)*.37f+.3f);
   for(int i=80;i>=24;i-=2)Dot(g,Color.FromArgb(8,Col(0xf4dfa0)),525,65,i);
   Dot(g,Col(0xffedb5),525,65,28);
   for(int i=0;i<48;i++){
    int x=rng.Next(335,690),y=rng.Next(50,108);
    Shape(g,Color.FromArgb(rng.Next(10,48),Ink),x,y,x+37,y-1,x+rng.Next(42,95),y+1,x+20,y+1);
   }
   for(int k=0;k<4;k++){
    var color=Col(new[]{0x48757d,0x2c5868,0x1a3b49,0x0e2531}[k]);
    var ridge=new List<PointF>();
    for(int x=0;x<=W+4;x+=2){
     double jag=Math.Sin(x*.044+k*2)*8+Math.Sin(x*.091+k)*4;
     float y=(float)(104+19*k+Math.Sin(x*.022+k*4)*14+jag+rng.Next(-3,4));
     if(k==0)y-=Math.Max(0,27-Math.Abs(x-442)*.68f);
     if(k==2)y-=Math.Max(0,37-Math.Abs(x-583)*.6f);
     ridge.Add(new PointF(x,y));
     if(k>0 && rng.Next(4)==0)Pine(g,rng,color,x,y+5,rng.Next(6,9+k*5));
    }
    ridge.Add(new PointF(W+4,190));ridge.Add(new PointF(0,190));
    using(var b=new SolidBrush(color))g.FillPolygon(b,ridge.ToArray());
    if(k==2){
     Box(g,color,551,94,58,47);Box(g,color,560,81,38,27);
     Turret(g,561,82,10,color);Turret(g,576,65,15,color);Turret(g,587,76,8,color);Turret(g,602,89,13,color);Turret(g,549,97,8,color);
     for(int i=0;i<6;i++)Box(g,Gold,558+i*7,99,1.6f,3.4f);
     for(int i=0;i<3;i++){float x=462+i*11,y=51+(i==1?-8:2);Line(g,color,1,x,y,x+3,y+1.6f,x+6,y-1);}
    }
   }
   for(int i=0;i<24;i++)Pine(g,rng,Bg,rng.Next(608,692),193,rng.Next(55,142));
   for(int i=0;i<18;i++)Pine(g,rng,Bg,rng.Next(310,456),200,rng.Next(24,78));
   using(var b=new LinearGradientBrush(new Rectangle(0,0,540,188),Bg,Color.FromArgb(0,Bg),0f)){
    b.Blend=new Blend{Positions=new float[]{0,.48f,.72f,1},Factors=new float[]{0,.05f,.25f,1}};g.FillRectangle(b,0,0,540,188);
   }
   using(var b=new LinearGradientBrush(new Rectangle(0,137,W,52),Color.FromArgb(0,Bg),Bg,90f))g.FillRectangle(b,0,137,W,52);
   Text(g,"E N S H R O U D E D",Teal,12,32,31,168,22,true);
   Line(g,Color.FromArgb(110,Teal),1,178,42,231,42);Shape(g,Teal,230,42,233,39,236,42,233,45);
   Text(g,"Private Magic Chests",Ink,40,29,56,452,56,false,false,true);
   Text(g,"(No More Communism)",Gold,21,32,108,390,36,false,false,true);
  }
  return img;
 }
 internal static void Body(Graphics g,string path,string status,int progress,Color feedback){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  bool found=path.Length>0;
  Box(g,Col(0x304550),32,190,600,76,11);Box(g,Col(0x182a34),33,191,598,74,10);
  var c=found?Teal:Gold;
  Dot(g,Color.FromArgb(28,c),70,228,17);
  if(found)Line(g,c,2,63,228,68,233,77,223);
  else {Line(g,c,2,70,221,70,229);Dot(g,c,70,234,1.3f);}
  Text(g,found?"Enshrouded found":"Enshrouded not found",Ink,16,99,203,384,24,true);
  Text(g,found?path:"Select enshrouded.exe in your Steam folder.",Soft,13,99,228,390,22,false,false,false,true);
  if(progress>=0){
   Box(g,Col(0x29414a),32,277,600,3);
   Box(g,Teal,32,277,Math.Min(100,progress)*6,3);
  }
  Text(g,status,feedback,14,32,progress>=0?284:280,600,31,false,true);
 }
 internal static void Button(Graphics g,int id,string label,bool hot,bool down,bool focus,bool enabled){
  float w=id==0?418:id==1?168:106,h=id==2?38:52;
  g.SmoothingMode=SmoothingMode.AntiAlias;
  Color fill=id==0?(down?Col(0xdcae5f):hot?Col(0xffdb91):Gold):down?Col(0x182831):hot?Col(0x304c58):Col(0x213640);
  if(!enabled)fill=Col(0x243740);
  Color fg=enabled?(id==0?Bg:Ink):Col(0x8cabb4);
  Box(g,fill,0,0,w,h,8);
  if(id==0){
   Text(g,label,fg,17,0,0,w,h,true,true);
   Line(g,fg,1.8f,w-39,26,w-24,26);Line(g,fg,1.8f,w-31,19,w-24,26,w-31,33);
  }else if(id==1){
   Text(g,label,fg,15,0,0,w-17,h,false,true);Line(g,fg,1.5f,w-34,24,w-29,29,w-24,24);
  }else Text(g,label,fg,14,0,0,w,h,true,true);
  if(focus)using(var pen=new Pen(fg,1){DashStyle=DashStyle.Dot})g.DrawRectangle(pen,5,5,w-10,h-10);
 }
}

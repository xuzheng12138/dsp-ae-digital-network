using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Globalization;
using AE;
class Render {
    static readonly Color[] pal={Color.FromArgb(30,48,65),Color.FromArgb(94,127,146),Color.FromArgb(12,161,159),Color.FromArgb(93,255,220),Color.FromArgb(213,230,231)};
    static void MeshJSON(){
        using(var w=new StreamWriter("build/mesh.json",false,new System.Text.UTF8Encoding(false))){
            w.Write("[");
            for(int k=0;k<6;k++){
                if(k>0)w.Write(",");
                var g=Shape.Build(k/2,k%2==1);
                w.Write("[");bool first=true;
                for(int c=0;c<5;c++) {
                    var a=g.F[c];
                    for(int i=0;i<a.Count;i+=6){
                        if(!first)w.Write(",");first=false;
                        w.Write("["+c);
                        foreach(int off in new int[]{0,1,2,5}){
                            var p=g.V[a[i+off]];
                            w.Write(","+p.x.ToString("0.####")+","+p.y.ToString("0.####")+","+p.z.ToString("0.####"));
                        }
                        w.Write("]");
                    }
                }
                w.Write("]");
            }
            w.Write("]");
        }
    }
    static void Draw(Graphics gfx,int type,double cx,double cy,double scale){
        List<Tuple<double,PointF[],Color>> polys=new List<Tuple<double,PointF[],Color>>();
        double yaw=type==1?.61:.64,tilt=.36;
        for(int part=0;part<2;part++){
            var g=Shape.Build(type,part==1);
            for(int c=0;c<5;c++){
                var f=g.F[c];
                for(int i=0;i<f.Count;i+=6){
                    var points=new PointF[4];
                    double d=0;int j=0;
                    foreach(int off in new int[]{0,1,2,5}){
                        Pt p=g.V[f[i+off]];
                        double X=p.x*Math.Cos(yaw)+p.z*Math.Sin(yaw),Z=-p.x*Math.Sin(yaw)+p.z*Math.Cos(yaw);
                        double Y=p.y+(part==1&&type==1?.53:0);
                        points[j++]=new PointF((float)(cx+X*scale),(float)(cy-scale*(Y*Math.Cos(tilt)+Z*Math.Sin(tilt))));
                        d+=Z*Math.Cos(tilt)-Y*Math.Sin(tilt);
                    }
                    double x=points[1].X-points[0].X,y=points[1].Y-points[0].Y,u=points[2].X-points[0].X,v=points[2].Y-points[0].Y;
                    if(x*v-y*u<=0)continue;
                    double light=c==3?1:.77+.26*Math.Sin(i*.164+type*.4)+(c==0?.24:0);
                    Color k=pal[c];var color=Color.FromArgb(Math.Min(255,(int)(k.R*light)),Math.Min(255,(int)(k.G*light)),Math.Min(255,(int)(k.B*light)));
                    polys.Add(Tuple.Create(d,points,color));
                }
            }
        }
        polys.Sort((p,q)=>q.Item1.CompareTo(p.Item1));
        using(var shade=new SolidBrush(Color.FromArgb(90,0,9,13)))gfx.FillEllipse(shade,(float)(cx-scale*.75),(float)(cy-scale*.16),(float)(scale*1.50),(float)(scale*.39));
        foreach(var poly in polys){
            using(var b=new SolidBrush(poly.Item3))gfx.FillPolygon(b,poly.Item2);
            using(var p=new Pen(poly.Item3,.58f))gfx.DrawPolygon(p,poly.Item2);
        }
    }
    static void Title(Graphics g,string s,int x,int y,int size,Color c,bool strong=false){
        using(var b=new SolidBrush(c))using(var f=new Font("Microsoft YaHei UI",size,strong?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))g.DrawString(s,f,b,x,y);
    }
    public static void Main(){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        MeshJSON();
        using(var b=new Bitmap(1500,680))using(var g=Graphics.FromImage(b)){
            g.Clear(Color.FromArgb(9,18,29));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Title(g,"AE",45,20,50,pal[3],true);Title(g,"Digital storage and autocrafting",150,36,29,pal[4],true);
            Title(g,"MODULES    /    0.2",1218,48,18,pal[1]);
            using(var line=new Pen(Color.FromArgb(38,65,80),1)){
                g.DrawLine(line,48,110,1450,110);
                for(int i=0;i<3;i++){
                    int x=47+480*i;
                    Title(g,"0"+(i+1),x,142,20,pal[2],true);
                    if(i>0)g.DrawLine(line,x-24,142,x-24,620);
                    for(int j=-3;j<=3;j++)g.DrawEllipse(line,x+54+13*j,424+4*j,310-26*j,96-8*j);
                    Draw(g,i,x+211,465,new[]{146,173,208}[i]);
                    Title(g,new[]{"Network controller","Drive","Machine interface"}[i],x+18,551,28,pal[4],true);
                    Title(g,new[]{"Schedule 1 to 32 batches at once","Shared storage  /  4K to 1M","Mining, smelting and assembly"}[i],x+18,600,18,Color.FromArgb(143,173,189));
                }
            }
            b.Save("build/AE-Models.png",System.Drawing.Imaging.ImageFormat.Png);
        }
        using(var b=new Bitmap(256,256))using(var g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(11,26,41));Draw(g,0,145,214,98);
            Title(g,"AE",10,4,50,pal[3],true);b.Save("build/icon.png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}

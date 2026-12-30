using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using AE;

// Orthographic mesh preview. Depth is evaluated at each covered pixel.
class Preview {
    const int W=960,H=412;
    static readonly Color[] pal={Color.FromArgb(31,48,64),Color.FromArgb(96,135,149),Color.FromArgb(15,150,153),Color.FromArgb(85,247,212),Color.FromArgb(215,230,233)};
    static readonly int[] pixel=new int[W*H],basePixels=new int[W*H];
    static readonly double[] depth=new double[W*H];
    static readonly Shape[] meshes=new Shape[6];
    static Pt Project(Pt p,double yaw,double tilt,int type,double dy,double scale) {
        double x=Math.Cos(yaw)*p.x+Math.Sin(yaw)*p.z, z=Math.Cos(yaw)*p.z-Math.Sin(yaw)*p.x, y=p.y+dy;
        return new Pt(160+320*type+x*scale, 291-(y*Math.Cos(tilt)+z*Math.Sin(tilt))*scale,
            (z*Math.Cos(tilt)-y*Math.Sin(tilt))*scale);
    }
    static int C(double a){return Math.Min(255,Math.Max(0,(int)a));}
    static void Render(int n,double phase){
        int type=n/2;bool rotor=n%2==1;
        var g=meshes[n];
        var v=new Pt[g.V.Count];
        double tilt=.36+.08*Math.Sin(phase);
        double yaw=.52+.39*Math.Sin(phase)+((type==1 || !rotor)?0:phase);
        double lift=type==1 && rotor?.55+.44*Math.Sin(phase*2):0;
        for(int i=0;i<v.Length;i++)v[i]=Project(g.V[i],yaw,tilt,type,lift,type==0?102:type==1?120:154);
        for(int j=0;j<5;j++){
            var a=g.F[j];
            for(int i=0;i<a.Count;i+=3){
                Pt p=v[a[i]],q=v[a[i+1]],r=v[a[i+2]];
                var dx=q.x-p.x;var dy=q.y-p.y;var dz=q.z-p.z;
                var ex=r.x-p.x;var ey=r.y-p.y;var ez=r.z-p.z;
                double det=dx*ey-dy*ex;
                if(det<.00001)continue;
                double nx=dy*ez-dz*ey,ny=dz*ex-dx*ez;
                double f=.52+.6*Math.Max(0,(nx*.44+ny*.75+det*.45)/Math.Sqrt(nx*nx+ny*ny+det*det));
                if(j==3)f=.91+.09*Math.Sin(phase*3);
                var col=pal[j];int rgb=Color.FromArgb(C(col.R*f),C(col.G*f),C(col.B*f)).ToArgb();
                int x1=Math.Max(0,(int)Math.Min(p.x,Math.Min(q.x,r.x))),x2=Math.Min(W-1,(int)Math.Max(p.x,Math.Max(q.x,r.x)));
                int y1=Math.Max(0,(int)Math.Min(p.y,Math.Min(q.y,r.y))),y2=Math.Min(H-1,(int)Math.Max(p.y,Math.Max(q.y,r.y)));
                for(int y=y1;y<=y2;y++)for(int x=x1;x<=x2;x++){
                    double a1=((x-p.x)*ey-(y-p.y)*ex)/det,a2=(dx*(y-p.y)-dy*(x-p.x))/det;
                    if(a1<-.00001||a2<-.00001||a1+a2>1.00001)continue;
                    int k=y*W+x;double z=p.z+dz*a1+ez*a2;
                    if(z<depth[k]){pixel[k]=rgb;depth[k]=z;}
                }
            }
        }
    }
    static void Pixels(Bitmap b,int[] buf,bool read) {
        var data=b.LockBits(new Rectangle(0,0,W,H),read?ImageLockMode.ReadOnly:ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        if(read)Marshal.Copy(data.Scan0,buf,0,buf.Length);else Marshal.Copy(buf,0,data.Scan0,buf.Length);
        b.UnlockBits(data);
    }
    static void EmitFrame(BinaryWriter w,Bitmap b,bool first){
        var rgb=new MemoryStream();
        using(var indexed=new Bitmap(W,H,PixelFormat.Format8bppIndexed)){
            var cp=indexed.Palette;
            var colors=new System.Collections.Generic.Dictionary<int,byte>();
            int index=0;
            var counts=new System.Collections.Generic.Dictionary<int,int>();
            foreach(int col in pixel){int n;counts.TryGetValue(col,out n);counts[col]=n+1;}
            var ordered=new System.Collections.Generic.List<int>(counts.Keys);
            ordered.Sort((a,z)=>counts[z].CompareTo(counts[a]));
            foreach(int col in ordered){
                if(index<256){cp.Entries[index]=Color.FromArgb(col);colors[col]=(byte)index++;continue;}
                Color px=Color.FromArgb(col);int diff=int.MaxValue,best=0;
                for(int i=0;i<256;i++){
                    Color v=cp.Entries[i];int r=v.R-px.R,g=v.G-px.G,u=v.B-px.B;
                    int e=r*r+g*g+u*u;if(e<diff){diff=e;best=i;}
                }
                colors[col]=(byte)best;
            }
            indexed.Palette=cp;
            byte[] buf=new byte[pixel.Length];for(int i=0;i<pixel.Length;i++)buf[i]=colors[pixel[i]];
            var bits=indexed.LockBits(new Rectangle(0,0,W,H),ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
            Marshal.Copy(buf,0,bits.Scan0,buf.Length);indexed.UnlockBits(bits);indexed.Save(rgb,ImageFormat.Gif);
        }
        var gif=rgb.ToArray();
        int table=(gif[10]&128)==0?0:6<<(gif[10]&7);
        if(first){
            w.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));w.Write(gif,6,4);w.Write(new byte[]{0x70,0,0,0x21,0xff,11});
            w.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));w.Write(new byte[]{3,1,0,0,0});
        }
        int p=13+table;
        while(gif[p]==0x21){p+=2;while(gif[p]!=0)p+=gif[p]+1;p++;}
        if(gif[p]!=0x2c)throw new Exception("Malformed image");
        w.Write(new byte[]{0x21,0xf9,4,4,6,0,0,0});w.Write(gif,p,9);
        if((gif[p+9]&128)==0){w.Write((byte)(128|(gif[10]&7)|(gif[p+9]&64)));w.Write(gif,13,table);}
        else w.Write(gif[p+9]);
        w.Write(gif,p+10,gif.Length-p-11);
    }
    static void Main(){
        for(int i=0;i<6;i++)meshes[i]=Shape.Build(i/2,i%2==1);
        using(var b=new Bitmap(W,H,PixelFormat.Format32bppArgb)){
            using(var g=Graphics.FromImage(b))using(var font=new Font("Microsoft YaHei UI",14,FontStyle.Bold))
            using(var tag=new Font("Microsoft YaHei UI",10))using(var green=new SolidBrush(pal[3]))
            using(var white=new SolidBrush(pal[4]))using(var dim=new SolidBrush(Color.FromArgb(160,188,201)))
            using(var pen=new Pen(Color.FromArgb(32,60,75),1)) {
                g.Clear(Color.FromArgb(8,18,30));g.SmoothingMode=SmoothingMode.AntiAlias;
                g.DrawString("AE    /    Digital storage and autocrafting",font,green,23,17);
                g.DrawString("MODULE  PREVIEW     0.2",tag,dim,769,24);g.DrawLine(pen,26,59,934,59);
                string[] names={"Controller","Drive","Machine interface"};
                string[] sub={"Plan jobs and run batches","Expand storage and restock","Register recipes and feed batches"};
                for(int i=0;i<3;i++){
                    int x=320*i;
                    if(i>0)g.DrawLine(pen,x,85,x,388);
                    g.DrawString("0"+(i+1),tag,green,x+31,82);
                    for(int j=0;j<3;j++)g.DrawEllipse(pen,x+36+13*j,252+5*j,248-26*j,76-10*j);
                    g.DrawString(names[i],font,white,x+30,332);
                    g.DrawString(sub[i],tag,dim,x+31,365);
                }
            }
            Pixels(b,basePixels,true);
            using(var output=new BinaryWriter(File.Create("build/AE-Preview.gif"))){
                for(int k=0;k<64;k++){
                    Array.Copy(basePixels,pixel,pixel.Length);for(int i=0;i<depth.Length;i++)depth[i]=10000;
                    for(int n=0;n<6;n++)Render(n,k*Math.PI/32);
                    Pixels(b,pixel,false);
                    if(k==0)b.Save("build/ModelCheck.png",ImageFormat.Png);
                    EmitFrame(output,b,k==0);
                }
                output.Write((byte)59);
            }
        }
        using(var check=Image.FromFile("build/AE-Preview.gif")){
            int n=check.GetFrameCount(FrameDimension.Time);
            if(n!=64)throw new Exception("Wrong frame count");
            check.SelectActiveFrame(FrameDimension.Time,32);
            check.Save("build/FrameCheck.png",ImageFormat.Png);
            Console.WriteLine("Preview validated: "+n+" frames");
        }
    }
}

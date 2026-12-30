using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;
using AE;
class TechMap {
    static Color mint=Color.FromArgb(101,246,208), light=Color.FromArgb(222,240,247),
        faded=Color.FromArgb(153,183,203), line=Color.FromArgb(90,145,161);
    static void Text(Graphics g,string s,float x,float y,int size,Color color,bool bold=false){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))g.DrawString(s,f,b,x,y);
    }
    static int X(Topic n){return 40+n.Column*296;}
    static int Y(Topic n){return 148+n.Row*142;}
    public static void Main(){
        Color[] types={Color.FromArgb(71,166,245),Color.FromArgb(246,96,86),Color.FromArgb(255,198,64),Color.FromArgb(195,128,246),Color.FromArgb(105,215,109)};
        using(var image=new Bitmap(1520,820))
        using(var g=Graphics.FromImage(image)){
            g.Clear(Color.FromArgb(9,21,32));g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            Text(g,"AE",36,24,52,mint,true);Text(g,"Digital network research",140,41,31,light,true);
            Text(g,"0.12.1     /     12 topics",1265,57,18,faded);
            using(var pen=new Pen(Color.FromArgb(36,66,83),2))g.DrawLine(pen,40,110,1480,110);
            using(var pen=new Pen(line,3))
            foreach(var n in Research.All){
                if(n.Parent<0)continue;
                var p=Research.Get(n.Parent);
                int x=X(p)+255,y=Y(p)+55,b=X(n),a=Y(n)+55;
                g.DrawLines(pen,new[]{new Point(x,y),new Point(x+19,y),new Point(x+19,a),new Point(b-4,a)});
                using(var tri=new SolidBrush(line))g.FillPolygon(tri,new[]{new Point(b-9,a-6),new Point(b,a),new Point(b-9,a+6)});
            }
            foreach(var n in Research.All){
                int x=X(n),y=Y(n);
                using(var fill=new SolidBrush(n.Id==Research.Start?Color.FromArgb(20,64,67):Color.FromArgb(20,42,59)))g.FillRectangle(fill,x,y,255,110);
                using(var accent=new SolidBrush(n.Id==Research.Start?mint:types[n.Colors-1]))g.FillRectangle(accent,x,y,4,110);
                Text(g,n.English,x+15,y+11,18,n.Id==Research.Start?mint:light,true);
                for(int i=0;i<n.Colors;i++){
                    int dx=x+29+i*23,dy=y+57;
                    using(var b=new SolidBrush(types[i]))g.FillPolygon(b,new[]{new Point(dx,dy-9),new Point(dx+9,dy),new Point(dx,dy+9),new Point(dx-9,dy)});
                }
                Text(g,"× "+n.Price,x+26+n.Colors*23,y+43,18,light);
                string[] captions={"Controller and 4K drive","Miners, pumps, oil","Production and matrices","Ports, stations, backpack","Labs draw matrices","Needs interstellar logistics","32,768 items per drive","262,144 items per drive","1,048,576 items per drive","Fuel for generators","Automatic spraying","Launches, whole planet"};
                Text(g,captions[n.Id-Research.Start],x+15,y+77,16,faded);
            }
            Text(g,"Start here",45,235,17,mint,true);
            Text(g,"Unlock Electromagnetic Matrix",45,263,17,faded);
            using(var pen=new Pen(Color.FromArgb(36,66,83),2))g.DrawLine(pen,40,718,1480,718);
            Text(g,"T   /   Research",40,749,20,mint,true);
            Text(g,"Queue topics on the native technology page. The cost applies to each matrix color.",266,749,19,light);
            Text(g,"F8   /   Select building",1260,749,20,mint,true);
            image.Save("build/AE-Tech.png",ImageFormat.Png);
        }
    }
}
